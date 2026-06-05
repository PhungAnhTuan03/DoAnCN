using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebTimViecThongMinh.Data;
using WebTimViecThongMinh.Models;

namespace WebTimViecThongMinh.Controllers
{
    [ApiController]
    [Route("api/saved-jobs")]
    [Authorize(Roles = SD.Role_User)]
    public class SavedJobsApiController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public SavedJobsApiController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        [HttpGet]
        public async Task<IActionResult> GetSavedJobs()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return Unauthorized();
            }

            var savedJobs = await _context.saved_Jobs
                .AsNoTracking()
                .Include(savedJob => savedJob.PostJob)
                    .ThenInclude(job => job!.applicationUser)
                .Include(savedJob => savedJob.PostJob)
                    .ThenInclude(job => job!.job_Location)
                .Where(savedJob => savedJob.ApplicationUserId == user.Id)
                .OrderByDescending(savedJob => savedJob.CreatedAt)
                .Select(savedJob => new
                {
                    savedJob.Id,
                    savedJob.PostJobId,
                    savedJob.CreatedAt,
                    jobName = savedJob.PostJob!.job_name,
                    companyName = savedJob.PostJob.applicationUser!.company_name,
                    companyImage = savedJob.PostJob.applicationUser.image_url,
                    location = savedJob.PostJob.job_Location!.province_name,
                    employmentType = savedJob.PostJob.employmentType,
                    savedJob.PostJob.salary_min,
                    savedJob.PostJob.salary_max,
                    savedJob.PostJob.apply_date
                })
                .ToListAsync();

            return Ok(savedJobs);
        }

        [HttpGet("ids")]
        public async Task<IActionResult> GetSavedJobIds()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return Unauthorized();
            }

            var ids = await _context.saved_Jobs
                .AsNoTracking()
                .Where(savedJob => savedJob.ApplicationUserId == user.Id)
                .Select(savedJob => savedJob.PostJobId)
                .ToListAsync();

            return Ok(ids);
        }

        [HttpPost]
        public async Task<IActionResult> SaveJob([FromBody] SaveJobRequest request)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return Unauthorized();
            }

            var jobExists = await _context.post_Jobs.AnyAsync(job => job.Id == request.PostJobId);
            if (!jobExists)
            {
                return NotFound(new { message = "Không tìm thấy công việc." });
            }

            var alreadySaved = await _context.saved_Jobs
                .AnyAsync(savedJob => savedJob.ApplicationUserId == user.Id && savedJob.PostJobId == request.PostJobId);

            if (!alreadySaved)
            {
                _context.saved_Jobs.Add(new SavedJob
                {
                    ApplicationUserId = user.Id,
                    PostJobId = request.PostJobId,
                    CreatedAt = DateTime.Now
                });
                await _context.SaveChangesAsync();
            }

            return Ok(new { saved = true, request.PostJobId });
        }

        [HttpDelete("{postJobId:int}")]
        public async Task<IActionResult> RemoveSavedJob(int postJobId)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return Unauthorized();
            }

            var savedJob = await _context.saved_Jobs
                .FirstOrDefaultAsync(item => item.ApplicationUserId == user.Id && item.PostJobId == postJobId);

            if (savedJob == null)
            {
                return NotFound(new { message = "Công việc này chưa được lưu." });
            }

            _context.saved_Jobs.Remove(savedJob);
            await _context.SaveChangesAsync();

            return Ok(new { saved = false, postJobId });
        }

        public class SaveJobRequest
        {
            public int PostJobId { get; set; }
        }
    }
}
