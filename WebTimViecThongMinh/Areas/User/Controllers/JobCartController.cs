using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebTimViecThongMinh.Data;
using WebTimViecThongMinh.Models;
using WebTimViecThongMinh.Repositories;

namespace WebTimViecThongMinh.Areas.User.Controllers
{
    [Area("User")]
    [Authorize(Roles = SD.Role_User)]
    public class JobCartController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IPostJobRepository _postJobRepository;
        private readonly UserManager<ApplicationUser> _userManager;

        public JobCartController(ApplicationDbContext context, IPostJobRepository postJobRepository, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _postJobRepository = postJobRepository;
            _userManager = userManager;
        }

        public async Task<IActionResult> Index()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return Unauthorized();
            }

            var items = await _context.saved_Jobs
                .AsNoTracking()
                .Include(savedJob => savedJob.PostJob)
                    .ThenInclude(job => job!.applicationUser)
                .Include(savedJob => savedJob.PostJob)
                    .ThenInclude(job => job!.job_Location)
                .Where(savedJob => savedJob.ApplicationUserId == user.Id)
                .OrderByDescending(savedJob => savedJob.CreatedAt)
                .Select(savedJob => new CartItem
                {
                    PostJobId = savedJob.PostJobId,
                    CompanyName = savedJob.PostJob!.applicationUser!.company_name,
                    JobName = savedJob.PostJob.job_name,
                    ProvinceName = savedJob.PostJob.job_Location!.province_name,
                    SalaryMin = savedJob.PostJob.salary_min,
                    SalaryMax = savedJob.PostJob.salary_max,
                    EmployerType = savedJob.PostJob.employmentType,
                    ApplyDate = savedJob.PostJob.apply_date,
                    Active = savedJob.PostJob.is_active == 1 && savedJob.PostJob.applicationUserId != null,
                    imageUrl = savedJob.PostJob.applicationUser.image_url
                })
                .ToListAsync();

            return View(new JobCart { Items = items });
        }

        [HttpGet]
        public async Task<IActionResult> CheckCartItem()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return Unauthorized();
            }

            var cartItemIds = await _context.saved_Jobs
                .AsNoTracking()
                .Where(savedJob => savedJob.ApplicationUserId == user.Id)
                .Select(savedJob => savedJob.PostJobId.ToString())
                .ToListAsync();

            return Ok(cartItemIds);
        }

        [HttpPost]
        public async Task<IActionResult> AddToCart(int Id)
        {
            var postJob = await _postJobRepository.GetByIdAsync(Id);
            var user = await _userManager.GetUserAsync(User);
            if (postJob == null || user == null)
            {
                return NotFound();
            }

            var alreadySaved = await _context.saved_Jobs
                .AnyAsync(savedJob => savedJob.ApplicationUserId == user.Id && savedJob.PostJobId == Id);

            if (!alreadySaved)
            {
                _context.saved_Jobs.Add(new SavedJob
                {
                    ApplicationUserId = user.Id,
                    PostJobId = Id,
                    CreatedAt = DateTime.Now
                });
                await _context.SaveChangesAsync();
            }

            return RedirectBack();
        }

        [HttpGet]
        public async Task<IActionResult> RemoveFromJobCart(int Id)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return Unauthorized();
            }

            var savedJob = await _context.saved_Jobs
                .FirstOrDefaultAsync(item => item.ApplicationUserId == user.Id && item.PostJobId == Id);

            if (savedJob != null)
            {
                _context.saved_Jobs.Remove(savedJob);
                await _context.SaveChangesAsync();
            }

            return RedirectBack();
        }

        private IActionResult RedirectBack()
        {
            var referer = Request.Headers.Referer.ToString();
            if (!string.IsNullOrWhiteSpace(referer))
            {
                return Redirect(referer);
            }

            return RedirectToAction(nameof(Index));
        }
    }
}
