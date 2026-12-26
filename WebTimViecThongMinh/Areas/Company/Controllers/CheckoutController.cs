using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebTimViecThongMinh.Models;
using WebTimViecThongMinh.Data;
using WebTimViecThongMinh.Services.Vnpay;

namespace WebTimViecThongMinh.Areas.Company.Controllers
{
    [Area("Company")]
    [Authorize(Roles = SD.Role_Company)]
    public class CheckoutController(IVnPayService service, SandboxQuery sandbox, UserManager<ApplicationUser> users,
        ApplicationDbContext db, ILogger<CheckoutController> logger) : Controller
    {
        [HttpGet]
        [ServiceFilter(typeof(PaymentUi))]
        [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
        public async Task<IActionResult> PaymentCallbackVnpay()
        {
            var response = service.PaymentExecute(Request.Query);
            if (response == null) return View("PaymentCallbackVnpay", "invalid");
            var order = await db.PaymentOrders.FindAsync(response.OrderId);
            if (order == null || order.CompanyId != users.GetUserId(User)) return NotFound();
            var state = response.AmountInHundredths != order.Amount * 100L ? "invalid"
                : order.Paid == true ? "paid"
                : response.ResponseCode == "24" ? "cancelled"
                : order.Paid == false || !response.Success ? "failed" : "pending";
            if (state == "pending" && sandbox.Enabled) ViewBag.PendingOrderId = order.Id;
            return View("PaymentCallbackVnpay", state);
        }

        [HttpPost, ValidateAntiForgeryToken]
        [ServiceFilter(typeof(PaymentUi))]
        public async Task<IActionResult> CheckSandbox(string id, CancellationToken cancellation)
        {
            if (!sandbox.Enabled || !Guid.TryParseExact(id, "N", out _)) return NotFound();
            var companyId = users.GetUserId(User);
            var order = await db.PaymentOrders.AsNoTracking()
                .SingleOrDefaultAsync(o => o.Id == id && o.CompanyId == companyId, cancellation);
            if (order == null) return NotFound();
            if (order.Paid != null)
                return View("PaymentCallbackVnpay", order.Paid == true ? "paid" : "failed");

            var response = await sandbox.CheckAsync(order, cancellation);
            if (response != null) await service.ConfirmAsync(response);
            var paid = await db.PaymentOrders.Where(o => o.Id == id).Select(o => o.Paid).SingleAsync(cancellation);
            if (paid == null) ViewBag.PendingOrderId = id;
            return View("PaymentCallbackVnpay", paid switch { true => "paid", false => "failed", null => "pending" });
        }

        [HttpGet, AllowAnonymous]
        [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
        public async Task<IActionResult> Ipn()
        {
            try
            {
                var response = service.PaymentExecute(Request.Query);
                return Reply(response == null ? "97" : await service.ConfirmAsync(response));
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Could not process VNPay IPN.");
                return Reply("99");
            }
        }

        private JsonResult Reply(string code) => Json(new Dictionary<string, string>
        {
            ["RspCode"] = code,
            ["Message"] = code switch
            {
                "00" => "Confirm Success", "01" => "Order not found",
                "02" => "Order already confirmed", "04" => "Invalid amount",
                "97" => "Invalid signature or parameters", _ => "Unknown error"
            }
        });
    }
}
