namespace WebTimViecThongMinh.Models;

public enum HiringStage { Submitted, Viewed, Screening, Interview, Hired, Rejected }

public static class HiringStages
{
    public static string Label(this HiringStage stage) => stage switch
    {
        HiringStage.Submitted => "Đã nộp",
        HiringStage.Viewed => "Đã xem CV",
        HiringStage.Screening => "Sàng lọc",
        HiringStage.Interview => "Phỏng vấn",
        HiringStage.Hired => "Trúng tuyển",
        HiringStage.Rejected => "Từ chối",
        _ => throw new ArgumentOutOfRangeException(nameof(stage))
    };

    public static HiringStage[] Next(this HiringStage stage) => stage switch
    {
        HiringStage.Submitted or HiringStage.Viewed => [HiringStage.Screening, HiringStage.Rejected],
        HiringStage.Screening => [HiringStage.Interview, HiringStage.Rejected],
        HiringStage.Interview => [HiringStage.Hired, HiringStage.Rejected],
        _ => []
    };
}

public class HiringNotice
{
    public int Id { get; set; }
    public required string Recipient { get; set; }
    public int ApplicationId { get; set; }
    public required ApplyJob Application { get; set; }
    public HiringStage? Stage { get; set; }
    public required string Message { get; set; }
    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
    public bool IsRead { get; set; }
}
