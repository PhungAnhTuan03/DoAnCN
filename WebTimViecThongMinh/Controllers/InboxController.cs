using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebTimViecThongMinh.Data;
using WebTimViecThongMinh.Models;
using WebTimViecThongMinh.Services;

namespace WebTimViecThongMinh.Controllers;

[Authorize(Roles = SD.Role_User + "," + SD.Role_Company)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
[Route("inbox")]
public class InboxController(ApplicationDbContext db, UserManager<ApplicationUser> users, HiringUpdates updates) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var id = users.GetUserId(User);
        if (id == null) return Unauthorized();
        var inbox = db.HiringNotices.Where(n => n.Recipient == id);
        var items = await inbox.OrderByDescending(n => n.Id).Take(30).Select(n => new
        {
            n.Id, n.Message, n.IsRead, n.ApplicationId,
            Job = n.Application.post_Job!.job_name, n.CreatedUtc
        }).ToListAsync();
        return Json(new { unread = await inbox.CountAsync(n => !n.IsRead), items });
    }

    [HttpPost("read"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Read(int through)
    {
        var id = users.GetUserId(User);
        if (id == null) return Unauthorized();
        var count = await db.HiringNotices.Where(n => n.Recipient == id && !n.IsRead && n.Id <= through)
            .ExecuteUpdateAsync(s => s.SetProperty(n => n.IsRead, true));
        if (count > 0) await updates.PublishAsync(id);
        return NoContent();
    }
}
