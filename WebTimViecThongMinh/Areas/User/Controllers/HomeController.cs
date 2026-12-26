using System.ComponentModel.DataAnnotations;
using iTextSharp.text.pdf;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using WebTimViecThongMinh.Data;
using WebTimViecThongMinh.Models;
using WebTimViecThongMinh.Repositories;
using WebTimViecThongMinh.Services;

namespace WebTimViecThongMinh.Areas.User.Controllers;

[Area("User")]
[Authorize(Roles = SD.Role_User)]
public class HomeController(ApplicationDbContext context, IPostJobRepository posts,
    UserManager<ApplicationUser> users, IApplyJobRepository applications, CvStorage storage) : Controller
{
    [HttpGet]
    public async Task<IActionResult> ListApply()
    {
        var userId = users.GetUserId(User);
        if (userId == null) return NotFound();
        return View(await applications.GetAllApplyByUserIdAsync(userId));
    }

    [HttpGet]
    public async Task<IActionResult> DetailsApply(int id)
    {
        var application = await applications.GetByIdAsync(id);
        var user = await users.GetUserAsync(User);
        if (application == null || user == null || application.applicationUserId != user.Id)
            return NotFound();
        ViewBag.InfoUser = user;
        return View(application);
    }

    [HttpGet]
    public async Task<IActionResult> Apply_job(int id)
    {
        var user = await users.GetUserAsync(User);
        var post = await posts.GetByIdAsync(id);
        if (user == null || post == null) return NotFound();
        var existing = await ExistingApplication(user.Id, id);
        if (existing != null) return RedirectToAction(nameof(DetailsApply), new { id = existing });
        if (!post.AcceptsApplications) return ClosedJob(post);
        ViewBag.post_jobs = post;
        return View(new ApplyJob { FullName = user.fullname, Email = user.Email });
    }

    private IActionResult ClosedJob(PostJob post)
    {
        if (!post.Availability.Expired) return NotFound();
        return RedirectToAction("Details", "Home", new { area = "", id = post.Id });
    }

    private Task<int?> ExistingApplication(string userId, int jobId) =>
        context.apply_Jobs.Where(a => a.applicationUserId == userId && a.post_JobId == jobId)
            .Select(a => (int?)a.Id).FirstOrDefaultAsync();

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Apply_job(int id, [Bind("FullName,Email,cover_letter")] ApplyJob application, IFormFile? url_cv)
    {
        var userId = users.GetUserId(User);
        var post = await posts.GetByIdAsync(id);
        if (userId == null || post == null) return NotFound();
        if (!post.AcceptsApplications) return ClosedJob(post);
        var existing = await ExistingApplication(userId, id);
        if (existing != null) return RedirectToAction(nameof(DetailsApply), new { id = existing });

        ViewBag.post_jobs = post;
        application.FullName = application.FullName?.Trim();
        application.Email = application.Email?.Trim();
        application.cover_letter = application.cover_letter?.Trim();
        if (string.IsNullOrEmpty(application.FullName))
            ModelState.AddModelError(nameof(application.FullName), "Vui lòng nhập họ tên.");
        if (string.IsNullOrEmpty(application.Email) || !new EmailAddressAttribute().IsValid(application.Email))
            ModelState.AddModelError(nameof(application.Email), "Vui lòng nhập email hợp lệ.");
        if (string.IsNullOrEmpty(application.cover_letter))
            ModelState.AddModelError(nameof(application.cover_letter), "Vui lòng nhập thư giới thiệu.");
        if (url_cv == null || !IsValidPdf(url_cv))
            ModelState.AddModelError(nameof(url_cv), "Hãy chọn tệp PDF đọc được, có ít nhất một trang và tối đa 10 MB.");
        if (!ModelState.IsValid || url_cv == null) return View(application);

        application.post_JobId = post.Id;
        application.application_userId = post.applicationUserId;
        application.applicationUserId = userId;
        application.imageCompany = post.applicationUser?.image_url;
        application.companyName = post.applicationUser?.company_name;
        application.emailCompany = post.applicationUser?.Email;
        application.contact_noCompany = post.applicationUser?.mobile_no;
        application.create_at = application.update_at = DateTime.Now;
        try
        {
            application.url_cv = await storage.SaveAsync(url_cv);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            ModelState.AddModelError(nameof(url_cv), "Không thể lưu CV. Vui lòng thử lại.");
            return View(application);
        }

        try
        {
            await applications.AddAsync(application);
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2601 or 2627 })
        {
            // A concurrent submit may have won after the initial check.
            storage.RemoveUpload(application.url_cv);
            existing = await ExistingApplication(userId, id);
            if (existing == null) throw;
            return RedirectToAction(nameof(DetailsApply), new { id = existing });
        }
        catch
        {
            storage.RemoveUpload(application.url_cv);
            throw;
        }
        return RedirectToAction(nameof(ListApply));
    }

    private static bool IsValidPdf(IFormFile file)
    {
        if (file.Length is <= 0 or > 10 * 1024 * 1024 ||
            !Path.GetExtension(file.FileName).Equals(".pdf", StringComparison.OrdinalIgnoreCase)) return false;
        try
        {
            using var stream = file.OpenReadStream();
            using var reader = new PdfReader(stream);
            return reader.NumberOfPages > 0;
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            return false;
        }
    }
}
