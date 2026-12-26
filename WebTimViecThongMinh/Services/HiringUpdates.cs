using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using WebTimViecThongMinh.Data;
using WebTimViecThongMinh.Models;

namespace WebTimViecThongMinh.Services;

[Authorize(Roles = SD.Role_User + "," + SD.Role_Company)]
public sealed class HiringHub : Hub { }

public class HiringUpdates(ApplicationDbContext db, IHubContext<HiringHub> hub, ILogger<HiringUpdates> logger)
{
    // Save the event in the same transaction as the change. The hub carries no CV or message.
    public void Queue(ApplyJob application, string? recipient, string message, HiringStage? stage = null)
    {
        if (string.IsNullOrEmpty(recipient)) return;
        db.HiringNotices.Add(new HiringNotice
        {
            Recipient = recipient, Application = application, Stage = stage, Message = message
        });
    }

    public async Task PublishAsync(string? recipient)
    {
        if (string.IsNullOrEmpty(recipient)) return;
        try { await hub.Clients.User(recipient).SendAsync("InboxChanged"); }
        catch (Exception e)
        {
            logger.LogWarning(e, "Live delivery failed. The notification is available in the inbox.");
        }
    }

    public async Task<bool> AdvanceAsync(ApplyJob application, HiringStage stage, DateTime? interview = null)
    {
        var viewed = application.Stage == HiringStage.Submitted && stage == HiringStage.Viewed;
        if (!viewed && !application.Stage.Next().Contains(stage)) return false;
        application.Stage = stage;
        application.update_at = DateTime.Now;
        if (stage == HiringStage.Interview) application.InterviewAt = interview;
        var message = stage switch
        {
            HiringStage.Viewed => "Nhà tuyển dụng đã mở CV",
            HiringStage.Screening => "Hồ sơ đang được sàng lọc",
            HiringStage.Interview => $"Mời bạn phỏng vấn lúc {interview:HH:mm dd/MM/yyyy}",
            HiringStage.Hired => "Bạn đã trúng tuyển",
            HiringStage.Rejected => "Hồ sơ chưa được chọn",
            _ => throw new ArgumentOutOfRangeException(nameof(stage))
        };
        Queue(application, application.applicationUserId, message, stage);
        try { await db.SaveChangesAsync(); }
        catch (DbUpdateConcurrencyException) { return false; }
        await PublishAsync(application.applicationUserId);
        return true;
    }
}
