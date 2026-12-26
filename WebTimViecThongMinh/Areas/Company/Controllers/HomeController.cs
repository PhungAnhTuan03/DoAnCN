using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using WebTimViecThongMinh.Data;
using WebTimViecThongMinh.Models;
using WebTimViecThongMinh.Repositories;
using WebTimViecThongMinh.Services.Vnpay;
using WebTimViecThongMinh.Services;

namespace WebTimViecThongMinh.Areas.Company.Controllers
{
    [Area("Company")]
    [Authorize(Roles = SD.Role_Company)]

    public class HomeController : Controller
    {
        private readonly ILocationRepository _locationRepository;
        private readonly IExperienceRepository _experience;
        private readonly IMajorRepository _major;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ApplicationDbContext _context;
        private readonly IPostJobRepository _post_job;
        private readonly IApplyJobRepository _apply_job;
        private readonly IVnPayRepository _vpnPayRepository;
        private readonly PaymentUi _paymentUi;
        private readonly HiringUpdates _updates;

        public HomeController(ApplicationDbContext context,
            ILocationRepository locationRepository,
            IExperienceRepository experience,
            IMajorRepository major,
            IPostJobRepository post_job,
            IVnPayRepository vpnPayRepository,
            PaymentUi paymentUi, HiringUpdates updates,
            UserManager<ApplicationUser> userManager,
            IApplyJobRepository apply_job)
        {
            _context = context;
            _locationRepository = locationRepository;
            _experience = experience;
            _major = major;
            _post_job = post_job;
            _userManager = userManager;
            _apply_job = apply_job;
            _vpnPayRepository = vpnPayRepository;
            _paymentUi = paymentUi;
            _updates = updates;
        }

        private bool IsImageFile(IFormFile file)
        {
            // Kiểm tra phần mở rộng của file có phải là ảnh hay không
            var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".gif" };
            var fileExtension = Path.GetExtension(file.FileName).ToLowerInvariant();

            // Kiểm tra kiểu MIME của file để đảm bảo đó là ảnh
            var mimeType = file.ContentType.ToLowerInvariant();
            if (!mimeType.StartsWith("image/"))
            {
                return false;
            }

            return allowedExtensions.Contains(fileExtension);
        }

        //Hàm lưu ảnh
        private async Task<string> SaveImage(IFormFile image)
        {
            try
            {
                // Kiểm tra và tạo thư mục nếu không tồn tại
                var directory = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot/img");
                if (!Directory.Exists(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                // Đảm bảo tên ảnh là duy nhất khi upload
                var fileName = Guid.NewGuid().ToString() + "_" + Path.GetFileNameWithoutExtension(image.FileName) + Path.GetExtension(image.FileName);
                var savePath = Path.Combine(directory, fileName);

                using (var fileStream = new FileStream(savePath, FileMode.Create))
                {
                    await image.CopyToAsync(fileStream);
                }

                return "/img/" + fileName;
            }
            catch (Exception e)
            {
                // Ghi log chi tiết về lỗi
                Console.WriteLine($"Error while saving image: {e.Message}, {e.StackTrace}");
                throw; // Ném lại lỗi để có thể xử lý ở nơi khác
            }
        }

        private bool IsFileSizeValid(IFormFile file)
        {
            // Kiểm tra kích thước file không vượt quá 10MB
            var maxSize = 10 * 1024 * 1024; // 10MB
            return file.Length <= maxSize;
        }
        // GET: Company/Home
        public async Task<IActionResult> Index()
        {
            var find_company = await _userManager.GetUserAsync(User);
            if (find_company == null)
            {
                return NotFound("Chưa đăng nhập");
            }
            if (_paymentUi.Enabled)
                ViewBag.TotalPayment = await _vpnPayRepository.TotalMoneyByCompanyId(find_company.Id);
            //Tổng ứng viên nôp cv
            ViewBag.CountAllJobSeekerByIdCompany = await _apply_job.CountAllJobSeekerByIdCompany(find_company.Id);
            //Tổng ứng viên nộp cv chưa được duyệt
            ViewBag.CountAllunapprovedByIdCompany = await _apply_job.CountAllunapprovedByIdCompany(find_company.Id);
            //Tổng số lượng bài đã đăng
            ViewBag.CountPosted = await _post_job.CountAllPostByIdCompany(find_company.Id);
            return View(find_company);
        }
        // GET: Company/Home
        public async Task<IActionResult> _Layout_Company()
        {
            var find_company = await _userManager.GetUserAsync(User);
            if (find_company == null)
            {
                return NotFound("Chưa đăng nhập");
            }
            ViewBag.Company = find_company;
            return View(find_company);
        }
        // GET: Company/view_post
        public async Task<IActionResult> ViewPost()
        {
            var find_user = await _userManager.GetUserAsync(User);
            if (find_user != null)
            {
                ViewBag.User = find_user;
                var post_jobs = await _post_job.GetAllByCompanyIdAsync(find_user.Id);
                return View(post_jobs);
            }
            else
            {
                return NotFound();
            }

        }

        public async Task<IActionResult> ViewListApplyJob()
        {
            var find_user = await _userManager.GetUserAsync(User);
            if (find_user != null)
            {

                var list_apply = await _apply_job.GetAllApplyByCompanyIdAsync(find_user.Id);
                return View(list_apply);
            }
            else
            {
                return NotFound();
            }
        }



        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Advance(int id, HiringStage stage, DateTime? interviewAt)
        {
            var job = await _apply_job.GetByIdAsync(id);
            var owner = _userManager.GetUserId(User);
            if (owner == null || job?.application_userId != owner || job.post_Job?.applicationUserId != owner)
                return NotFound();
            if (!ModelState.IsValid || !job.Stage.Next().Contains(stage))
                return BadRequest("Trạng thái không hợp lệ.");
            if (stage == HiringStage.Interview && (interviewAt == null || interviewAt <= DateTime.UtcNow.AddHours(7)))
            {
                ModelState.AddModelError("interviewAt", "Chọn thời gian phỏng vấn trong tương lai.");
                return View("DetailsApplyJob", job);
            }
            if (!await _updates.AdvanceAsync(job, stage, interviewAt))
                return Conflict("Hồ sơ vừa thay đổi. Vui lòng tải lại trang.");
            return RedirectToAction(nameof(DetailsApplyJob), new { id });
        }

        public async Task<IActionResult> DetailsApplyJob(int id)
        {
            var applyJob = await _apply_job.GetByIdAsync(id);
            if (applyJob == null || applyJob.application_userId != _userManager.GetUserId(User))
                return NotFound();
            return View(applyJob);
        }

        public async Task<IActionResult> Details(int id)
        {
            var job = await _post_job.GetByIdAsync(id);
            if (job == null || job.applicationUserId != _userManager.GetUserId(User))
                return NotFound();
            return View(job);
        }

        // GET: Company/Home/Create

        public async Task<IActionResult> CreatePostJob()
        {
            var find_company = await _userManager.GetUserAsync(User);
            if (find_company == null)
            {
                return NotFound("Chưa đăng nhập");
            }

            if (_paymentUi.Enabled && find_company.PostCount <= 0)
            {
                ViewBag.NoPostQuota = true;
                return View(new PostJob());
            }
            await LoadJobOptionsAsync();
            return View();
        }

        private async Task LoadJobOptionsAsync()
        {
            ViewBag.Locations = new SelectList(await _locationRepository.GetAllAsync(), "Id", "province_name");
            ViewBag.Experiences = new SelectList(await _experience.GetAllAsync(), "Id", "experience_name");
            ViewBag.Majors = new SelectList(await _major.GetAllAsync(), "Id", "major_name");
        }

        private async Task<bool> ValidateJobAsync(PostJob job, List<IFormFile> images)
        {
            if (string.IsNullOrWhiteSpace(job.job_name))
                ModelState.AddModelError(nameof(job.job_name), "Vui lòng nhập tên công việc.");
            if (job.salary_min < 0 || job.salary_max < 0 || job.salary_min > job.salary_max)
                ModelState.AddModelError(nameof(job.salary_max), "Khoảng lương không hợp lệ.");
            if (job.job_LocationId != null && await _context.job_location.FindAsync(job.job_LocationId) == null)
                ModelState.AddModelError(nameof(job.job_LocationId), "Địa điểm không hợp lệ.");
            if (job.experienceId != null && await _context.experience.FindAsync(job.experienceId) == null)
                ModelState.AddModelError(nameof(job.experienceId), "Kinh nghiệm không hợp lệ.");
            if (job.majorId != null && await _context.majors.FindAsync(job.majorId) == null)
                ModelState.AddModelError(nameof(job.majorId), "Chuyên ngành không hợp lệ.");
            if (images.Any(file => !IsImageFile(file) || !IsFileSizeValid(file)))
                ModelState.AddModelError(string.Empty, "Ảnh phải là JPG, PNG hoặc GIF và không quá 10 MB.");
            if (!ModelState.IsValid) await LoadJobOptionsAsync();
            return ModelState.IsValid;
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("job_name,job_description,required_skill,benefit,employmentType,salary_min,salary_max,detail_location,apply_date,job_LocationId,experienceId,majorId")] PostJob post_job, List<IFormFile> post_Job_Images)
        {
            var find_company = await _userManager.GetUserAsync(User);
            if (find_company == null)
            {
                return NotFound("Chưa đăng nhập");
            }

            var useQuota = _paymentUi.Enabled;
            if (useQuota && find_company.PostCount <= 0)
                return RedirectToAction(nameof(CreatePostJob));
            if (!await ValidateJobAsync(post_job, post_Job_Images))
                return View(nameof(CreatePostJob), post_job);

            post_job.applicationUserId = find_company.Id;
            post_job.post_Job_Images = new List<PostJobImage>();
            foreach (var image in post_Job_Images)
                post_job.post_Job_Images.Add(new PostJobImage { post_image_url = await SaveImage(image) });

            post_job.create_at = DateTime.Now;
            post_job.update_at = DateTime.Now;
            post_job.required_skill = post_job.required_skill?.Replace("\r\n", "\n");
            post_job.job_description = post_job.job_description?.Replace("\r\n", "\n");
            post_job.benefit = post_job.benefit?.Replace("\r\n", "\n");
            post_job.is_active = 1;
            if (!useQuota)
            {
                await _post_job.AddAsync(post_job);
                return RedirectToAction(nameof(ViewPost));
            }

            // Chỉ trừ lượt khi lưu tin thành công, kể cả khi gửi nhiều yêu cầu cùng lúc.
            await using var transaction = await _context.Database.BeginTransactionAsync();
            var updated = await _context.Users
                .Where(u => u.Id == find_company.Id && u.PostCount > 0)
                .ExecuteUpdateAsync(setters => setters.SetProperty(u => u.PostCount, u => u.PostCount - 1));
            if (updated == 0) return RedirectToAction(nameof(CreatePostJob));
            await _post_job.AddAsync(post_job);
            await transaction.CommitAsync();
            return RedirectToAction(nameof(ViewPost));
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var job = await _context.post_Jobs.FindAsync(id);
            if (job == null || job.applicationUserId != _userManager.GetUserId(User))
                return NotFound();
            await LoadJobOptionsAsync();
            return View(job);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, List<IFormFile> post_Job_Images)
        {
            var job = await _context.post_Jobs.FindAsync(id);
            if (job == null || job.applicationUserId != _userManager.GetUserId(User))
                return NotFound();

            await TryUpdateModelAsync(job, string.Empty,
                j => j.job_name, j => j.job_description, j => j.required_skill, j => j.benefit,
                j => j.employmentType, j => j.salary_min, j => j.salary_max, j => j.detail_location,
                j => j.apply_date, j => j.job_LocationId, j => j.experienceId, j => j.majorId);
            if (!await ValidateJobAsync(job, post_Job_Images)) return View(job);

            foreach (var image in post_Job_Images)
                _context.post_Jobs_images.Add(new PostJobImage { post_JobId = id, post_image_url = await SaveImage(image) });
            job.update_at = DateTime.Now;
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(ViewPost));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateFeedback(int id, [Bind("Feedback")] ApplyJob applyJob)
        {
            var applyjob = await _apply_job.GetByIdAsync(id);
            if (applyjob == null || applyjob.application_userId != _userManager.GetUserId(User))
            {
                return NotFound();
            }

            var feedback = applyJob.Feedback?.Trim();
            if (string.IsNullOrEmpty(feedback) || feedback.Length > 3000)
                ModelState.AddModelError(nameof(ApplyJob.Feedback), "Vui lòng nhập phản hồi từ 1 đến 3.000 ký tự.");
            if (!ModelState.IsValid) return View("DetailsApplyJob", applyjob);

            applyjob.Feedback = feedback;
            applyjob.update_at = DateTime.Now;
            _updates.Queue(applyjob, applyjob.applicationUserId, "Nhà tuyển dụng đã gửi phản hồi");
            try { await _apply_job.UpdateAsync(applyjob); }
            catch (DbUpdateConcurrencyException) { return Conflict("Hồ sơ vừa thay đổi. Vui lòng tải lại trang."); }
            await _updates.PublishAsync(applyjob.applicationUserId);
            return RedirectToAction("ViewListApplyJob", "Home", new { area = "Company" });

        }

        // GET: Company/Home/Delete/5
        public async Task<IActionResult> Delete(int id)
        {
            var post_job = await _post_job.GetByIdAsync(id);
            if (post_job == null || post_job.applicationUserId != _userManager.GetUserId(User))
            {
                return NotFound();
            }

            return View(post_job);
        }

        // POST: Company/Home/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var job = await _context.post_Jobs.FindAsync(id);
            if (job == null || job.applicationUserId != _userManager.GetUserId(User))
                return NotFound();
            await _post_job.DeleteAsync(job.Id);
            return RedirectToAction(nameof(ViewPost));
        }
    }
}
