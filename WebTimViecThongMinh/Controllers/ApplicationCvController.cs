using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using WebTimViecThongMinh.Models;
using WebTimViecThongMinh.Repositories;
using WebTimViecThongMinh.Services;

namespace WebTimViecThongMinh.Controllers;

[Authorize(Roles = SD.Role_User + "," + SD.Role_Company)]
public class ApplicationCvController(IApplyJobRepository applications, UserManager<ApplicationUser> users,
    CvStorage storage, HiringUpdates updates) : Controller
{
    [HttpGet("/applications/{id:int}/cv")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> ViewCv(int id)
    {
        var userId = users.GetUserId(User);
        var job = await applications.GetByIdAsync(id);
        if (userId == null || job == null) return NotFound();
        var applicant = User.IsInRole(SD.Role_User) && job.applicationUserId == userId;
        var employer = User.IsInRole(SD.Role_Company) && job.application_userId == userId
            && job.post_Job?.applicationUserId == userId;
        if (!applicant && !employer) return NotFound();

        var path = storage.Find(job.url_cv);
        if (path == null) return NotFound();
        if (employer && job.Stage == HiringStage.Submitted)
            await updates.AdvanceAsync(job, HiringStage.Viewed);
        Response.Headers["X-Content-Type-Options"] = "nosniff";
        return PhysicalFile(path, "application/pdf", enableRangeProcessing: true);
    }
}
