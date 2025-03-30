using WebTimViecThongMinh.Models.Vnpay;

namespace WebTimViecThongMinh.Services.Vnpay
{
    public interface IVnPayService
    {
        // tạo ra URL thanh toán tại VnPay
        string CreatePaymentUrl(PaymentInformationModel model, HttpContext context);
        //thực thi kiểm tra thông tin giao dịch và sẽ lưu lại khi thành công
        PaymentResponseModel PaymentExecute(IQueryCollection collections);

    }
}
