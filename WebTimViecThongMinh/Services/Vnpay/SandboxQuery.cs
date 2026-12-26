using System.Globalization;
using System.Text.Json;
using WebTimViecThongMinh.Libraries;
using WebTimViecThongMinh.Models.Vnpay;

namespace WebTimViecThongMinh.Services.Vnpay;

// Local development cannot receive public IPNs. Only a signed QueryDr reply can replace one.
public sealed class SandboxQuery(HttpClient http, IConfiguration config, IWebHostEnvironment env,
    ILogger<SandboxQuery> logger)
{
    private const string Endpoint = "https://sandbox.vnpayment.vn/merchant_webapi/api/transaction";
    public bool Enabled => env.IsDevelopment() &&
        config["Vnpay:BaseUrl"] == "https://sandbox.vnpayment.vn/paymentv2/vpcpay.html" &&
        !string.IsNullOrWhiteSpace(config["Vnpay:TmnCode"]) && !string.IsNullOrWhiteSpace(config["Vnpay:HashSecret"]);

    public async Task<PaymentResponseModel?> CheckAsync(PaymentOrder order, CancellationToken cancellation)
    {
        if (!Enabled) return null;
        var endpoint = new Uri(Endpoint);
        if (Uri.TryCreate(config["Vnpay:LocalQueryUrl"], UriKind.Absolute, out var local)
            && local.IsLoopback && local.Scheme == Uri.UriSchemeHttp)
            endpoint = local;

        var zone = TimeZoneInfo.FindSystemTimeZoneById(config["TimeZoneId"] ?? "SE Asia Standard Time");
        string Format(DateTime value) => TimeZoneInfo.ConvertTimeFromUtc(value, zone)
            .ToString("yyyyMMddHHmmss", CultureInfo.InvariantCulture);
        var terminal = config["Vnpay:TmnCode"]!;
        var secret = config["Vnpay:HashSecret"]!;
        var fields = new Dictionary<string, string>
        {
            ["vnp_RequestId"] = Guid.NewGuid().ToString("N"),
            ["vnp_Version"] = "2.1.0",
            ["vnp_Command"] = "querydr",
            ["vnp_TmnCode"] = terminal,
            ["vnp_TxnRef"] = order.Id,
            ["vnp_TransactionDate"] = Format(order.CreatedUtc),
            ["vnp_CreateDate"] = Format(DateTime.UtcNow),
            ["vnp_IpAddr"] = "127.0.0.1",
            ["vnp_OrderInfo"] = $"Kiem tra don {order.Id}"
        };
        fields["vnp_SecureHash"] = VnPayLibrary.Signature(string.Join("|", fields.Values), secret);

        try
        {
            using var res = await http.PostAsJsonAsync(endpoint, fields, cancellation);
            if (!res.IsSuccessStatusCode) return null;
            var data = await res.Content.ReadFromJsonAsync<Dictionary<string, JsonElement>>(cancellation);
            if (data == null) return null;
            string Field(string key) => data.TryGetValue("vnp_" + key, out var value) ? value.ToString() : "";
            string[] responseFields = ["ResponseId", "Command", "ResponseCode", "Message", "TmnCode",
                "TxnRef", "Amount", "BankCode", "PayDate", "TransactionNo", "TransactionType",
                "TransactionStatus", "OrderInfo", "PromotionCode", "PromotionAmount"];
            var signed = string.Join("|", responseFields.Select(Field));
            if (!VnPayLibrary.Matches(signed, secret, Field("SecureHash"))
                || Field("Command") != "querydr" || Field("ResponseCode") != "00"
                || Field("TransactionType") != "01" || Field("TransactionStatus") != "00"
                || Field("TmnCode") != terminal || Field("TxnRef") != order.Id
                || !long.TryParse(Field("Amount"), NumberStyles.None, CultureInfo.InvariantCulture, out var amount)
                || amount != order.Amount * 100L
                || !long.TryParse(Field("TransactionNo"), NumberStyles.None, CultureInfo.InvariantCulture, out var no)
                || no <= 0) return null;

            return new PaymentResponseModel(order.Id, Field("TransactionNo"), amount, "00", "00");
        }
        catch (Exception ex) when (ex is HttpRequestException or JsonException or TaskCanceledException)
        {
            logger.LogWarning("VNPay Sandbox did not return a usable QueryDr response for {OrderId}", order.Id);
            return null;
        }
    }
}
