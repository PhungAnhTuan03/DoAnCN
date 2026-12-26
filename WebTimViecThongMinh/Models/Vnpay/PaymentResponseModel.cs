namespace WebTimViecThongMinh.Models.Vnpay;

public sealed record PaymentResponseModel(string OrderId, string TransactionId, long AmountInHundredths,
    string ResponseCode, string Status)
{
    public bool Success => ResponseCode == "00" && Status == "00";
}
