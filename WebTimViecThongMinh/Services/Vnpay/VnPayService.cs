using System.Globalization;
using System.Net;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using WebTimViecThongMinh.Data;
using WebTimViecThongMinh.Libraries;
using WebTimViecThongMinh.Models;
using WebTimViecThongMinh.Models.Vnpay;

namespace WebTimViecThongMinh.Services.Vnpay;

public class VnPayService(ApplicationDbContext db, IConfiguration config, IWebHostEnvironment environment) : IVnPayService
{
    public bool IsConfigured => !string.IsNullOrWhiteSpace(config["Vnpay:TmnCode"])
        && !string.IsNullOrWhiteSpace(config["Vnpay:HashSecret"]);

    private string Setting(string name) => !string.IsNullOrWhiteSpace(config["Vnpay:" + name])
        ? config["Vnpay:" + name]! : throw new InvalidOperationException($"Thiếu cấu hình VNPay {name}.");

    public async Task<string> CreatePaymentUrlAsync(string companyId, int amount, HttpContext context)
    {
        var posts = PostingPackages.PostsFor(amount);
        if (posts == 0) throw new ArgumentOutOfRangeException(nameof(amount));
        var order = new PaymentOrder
        {
            Id = Guid.NewGuid().ToString("N"), CompanyId = companyId,
            Amount = amount, Posts = posts, CreatedUtc = DateTime.UtcNow
        };
        var now = TimeZoneInfo.ConvertTimeFromUtc(order.CreatedUtc,
            TimeZoneInfo.FindSystemTimeZoneById(config["TimeZoneId"] ?? "SE Asia Standard Time"));
        var callback = new Uri(Setting("PaymentBackReturnUrl"));
        var request = context.Request;
        if (environment.IsDevelopment() && callback.IsLoopback &&
            request.Host.Host is "localhost" or "127.0.0.1")
        {
            callback = new UriBuilder(callback) { Scheme = request.Scheme, Host = request.Host.Host,
                Port = request.Host.Port ?? -1 }.Uri;
        }
        var ip = context.Connection.RemoteIpAddress ?? IPAddress.Loopback;
        if (IPAddress.IsLoopback(ip)) ip = IPAddress.Loopback;
        if (ip.IsIPv4MappedToIPv6) ip = ip.MapToIPv4();

        var fields = new Dictionary<string, string>
        {
            ["vnp_Version"] = Setting("Version"), ["vnp_Command"] = Setting("Command"),
            ["vnp_TmnCode"] = Setting("TmnCode"), ["vnp_CurrCode"] = Setting("CurrCode"),
            ["vnp_Locale"] = Setting("Locale"), ["vnp_IpAddr"] = ip.ToString(),
            ["vnp_TxnRef"] = order.Id, ["vnp_ReturnUrl"] = callback.AbsoluteUri,
            ["vnp_OrderInfo"] = $"Nap {posts} luot dang tin", ["vnp_OrderType"] = "other",
            ["vnp_Amount"] = (amount * 100L).ToString(CultureInfo.InvariantCulture),
            ["vnp_CreateDate"] = now.ToString("yyyyMMddHHmmss", CultureInfo.InvariantCulture),
            ["vnp_ExpireDate"] = now.AddMinutes(15).ToString("yyyyMMddHHmmss", CultureInfo.InvariantCulture)
        };
        var url = VnPayLibrary.CreateRequestUrl(Setting("BaseUrl"), fields, Setting("HashSecret"));
        db.PaymentOrders.Add(order);
        await db.SaveChangesAsync();
        return url;
    }

    public PaymentResponseModel? PaymentExecute(IQueryCollection query)
    {
        if (!IsConfigured) return null;
        var data = VnPayLibrary.Verify(query, Setting("HashSecret"));
        if (data == null || data.GetValueOrDefault("vnp_TmnCode") != Setting("TmnCode")
            || !data.TryGetValue("vnp_TxnRef", out var id) || !Guid.TryParseExact(id, "N", out _)
            || !long.TryParse(data.GetValueOrDefault("vnp_Amount"), NumberStyles.None, CultureInfo.InvariantCulture, out var amount)
            || !data.TryGetValue("vnp_ResponseCode", out var code) || code.Length != 2
            || !data.TryGetValue("vnp_TransactionStatus", out var status) || status.Length != 2)
            return null;

        var number = data.GetValueOrDefault("vnp_TransactionNo") ?? "";
        var result = new PaymentResponseModel(id, number, amount, code, status);
        if (result.Success && (!long.TryParse(number, NumberStyles.None, CultureInfo.InvariantCulture, out var n) || n <= 0))
            return null;
        return result;
    }

    public async Task<string> ConfirmAsync(PaymentResponseModel response)
    {
        var order = await db.PaymentOrders.AsNoTracking().SingleOrDefaultAsync(o => o.Id == response.OrderId);
        if (order == null) return "01";
        if (response.AmountInHundredths != order.Amount * 100L) return "04";
        if (order.Paid != null) return "02";
        if (response.Success && await db.vnpays.AnyAsync(v => v.TransactionId == response.TransactionId))
            return "02";

        await using var transaction = await db.Database.BeginTransactionAsync();
        try
        {
            // Only one notification can claim a pending order, even during concurrent retries.
            var changed = await db.PaymentOrders.Where(o => o.Id == order.Id && o.Paid == null)
                .ExecuteUpdateAsync(set => set.SetProperty(o => o.Paid, response.Success)
                    .SetProperty(o => o.TransactionNo, response.Success ? response.TransactionId : null));
            if (changed != 1) return "02";
            if (response.Success)
            {
                var credited = await db.Users.Where(u => u.Id == order.CompanyId)
                    .ExecuteUpdateAsync(set => set.SetProperty(u => u.PostCount, u => u.PostCount + order.Posts));
                if (credited != 1) return "01";
                db.vnpays.Add(new VnpayModel
                {
                    applicationUserId = order.CompanyId, OrderId = order.Id, PaymentMethod = "VNPay",
                    TransactionId = response.TransactionId, PaymentId = response.TransactionId,
                    PostCount = order.Posts, Amount = order.Amount, create_at = DateTime.Now,
                    OrderDescription = $"Gói {order.Posts} lượt đăng tin"
                });
                await db.SaveChangesAsync();
            }
            await transaction.CommitAsync();
            return "00";
        }
        catch (SqlException ex) when (ex.Number is 2601 or 2627)
        {
            return "02";
        }
    }
}
