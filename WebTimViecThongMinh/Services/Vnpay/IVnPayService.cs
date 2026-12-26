using WebTimViecThongMinh.Models.Vnpay;

namespace WebTimViecThongMinh.Services.Vnpay;

public interface IVnPayService
{
    bool IsConfigured { get; }
    Task<string> CreatePaymentUrlAsync(string companyId, int amount, HttpContext context);
    PaymentResponseModel? PaymentExecute(IQueryCollection query);
    Task<string> ConfirmAsync(PaymentResponseModel response);
}
