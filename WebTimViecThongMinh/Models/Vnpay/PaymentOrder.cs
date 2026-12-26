namespace WebTimViecThongMinh.Models.Vnpay;

public class PaymentOrder
{
    public required string Id { get; set; }
    public required string CompanyId { get; set; }
    public int Amount { get; set; }
    public int Posts { get; set; }
    public DateTime CreatedUtc { get; set; }
    public string? TransactionNo { get; set; }
    public bool? Paid { get; set; }
}
