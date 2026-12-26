using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebTimViecThongMinh.Data;
using WebTimViecThongMinh.Models;
using WebTimViecThongMinh.Repositories;

namespace WebTimViecThongMinh.Controllers
{
    public class HomeController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IPostJobRepository _post_job;
        private readonly IUserRepository _user;

        public HomeController(ApplicationDbContext context, IPostJobRepository postJob, IUserRepository user)
        {
            _context = context;
            _post_job = postJob;
            _user = user;
        }

        public Task<IActionResult> Index(string job_name, string location, string experience, string salary, int pageNumber = 1)
            => JobList(job_name, location, experience, salary, pageNumber);

        [HttpGet]
        public Task<IActionResult> SearchJobs(string job_name, string location, string experience, string salary, int pageNumber = 1)
            => JobList(job_name, location, experience, salary, pageNumber, nameof(ListJob));

        public Task<IActionResult> ListJob(string job_name, string location, string experience, string salary, int pageNumber = 1)
            => JobList(job_name, location, experience, salary, pageNumber);

        private async Task<IActionResult> JobList(string job_name, string location, string experience, string salary, int pageNumber, string? viewName = null)
        {
            const int pageSize = 10;

            // Truy vấn dữ liệu PostJob từ cơ sở dữ liệu
            IQueryable<PostJob> query = _context.post_Jobs
                .AsNoTracking()
                .Include(b => b.job_Location)
                .Include(b => b.experience)
                .Include(b => b.applicationUser)
                .OrderByDescending(b => b.create_at).ThenByDescending(b => b.Id);

            query = ApplyJobFilters(query, job_name, location, experience, salary);
            ViewBag.JobName = job_name;
            ViewBag.Location = location;
            ViewBag.Experience = experience;
            ViewBag.Salary = salary;
            ViewBag.HasSearch = !string.IsNullOrWhiteSpace(job_name)
                || !string.IsNullOrWhiteSpace(location)
                || !string.IsNullOrWhiteSpace(experience)
                || !string.IsNullOrWhiteSpace(salary);

            try
            {
                // Tạo danh sách phân trang cho các công việc đã đăng
                var paginatedPostJobs = await PaginatedList<PostJob>.CreateAsync(query, pageNumber, pageSize);
                if (ControllerContext.ActionDescriptor.ActionName == nameof(Index))
                {
                    var open = await _context.post_Jobs.AsNoTracking()
                        .Where(j => j.is_active == 1 && j.applicationUserId != null && j.applicationUserId != ""
                            && (j.apply_date == null || j.apply_date >= DateTime.Today))
                        .GroupBy(j => 1)
                        .Select(g => new { Jobs = g.Count(), Companies = g.Select(j => j.applicationUserId).Distinct().Count(),
                            Interns = g.Count(j => j.employmentType == "Intern") }).SingleOrDefaultAsync();
                    ViewBag.OpenJobs = open?.Jobs ?? 0;
                    ViewBag.Companies = open?.Companies ?? 0;
                    ViewBag.Interns = open?.Interns ?? 0;
                }
                ViewBag.Count = paginatedPostJobs.TotalCount;
                return View(viewName, paginatedPostJobs);
            }
            catch (Exception ex) when (IsDatabaseUnavailable(ex))
            {
                ViewBag.Count = 0;
                ViewBag.DatabaseError = GetDatabaseUnavailableMessage();
                return View(viewName, PaginatedList<PostJob>.Empty(pageNumber, pageSize));
            }
        }

        public IActionResult About()
        {
            return View();
        }
        public IActionResult Contact()
        {
            return View();
        }

        public IActionResult ViewPost() => RedirectToAction(nameof(ListJob));

        [HttpGet]
        public async Task<IActionResult> Compare([FromQuery] int[] ids)
        {
            if (!ModelState.IsValid || ids.Length is < 2 or > 3 || ids.Any(i => i <= 0)
                || ids.Distinct().Count() != ids.Length)
                return BadRequest("Chọn 2 hoặc 3 tin khác nhau để so sánh.");

            var jobs = await _context.post_Jobs.AsNoTracking()
                .Include(j => j.applicationUser).Include(j => j.job_Location).Include(j => j.experience)
                .Where(j => ids.Contains(j.Id) && j.is_active == 1).ToListAsync();
            return View(jobs.OrderBy(j => Array.IndexOf(ids, j.Id)).ToList());
        }

        public async Task<IActionResult> Details(int id)
        {
            var post_job = await _post_job.GetByIdAsync(id);
            if (post_job == null)
            {
                return NotFound();
            }

            ViewBag.listRelatedJobs = await _post_job.GetRelatedAsync(post_job);
            ViewBag.imagesUrls = post_job.post_Job_Images?.Select(p => p.post_image_url).ToList() ?? [];
            return View(post_job);
        }

        public async Task<IActionResult> ListCompany()
        {
            var listUser = await _user.GetAllCompanyAsync();
            return View(listUser);
        }

        public async Task<IActionResult> DetailsCompany(string id)
        {
            if (string.IsNullOrWhiteSpace(id)) return NotFound();
            var find_user = await _user.GetByIdAsync(id);
            if (find_user != null && await _context.UserRoles.AnyAsync(ur => ur.UserId == id &&
                _context.Roles.Any(r => r.Id == ur.RoleId && r.Name == SD.Role_Company)))
            {
                ViewBag.CompanyJobs = await _context.post_Jobs
                    .AsNoTracking()
                    .Include(p => p.job_Location)
                    .Include(p => p.experience)
                    .Include(p => p.applicationUser)
                    .Where(p => p.applicationUserId == id)
                    .OrderByDescending(p => p.create_at).ThenByDescending(p => p.Id)
                    .ToListAsync();
                return View(find_user);
            }
            else
            {
                return NotFound();
            }
        }



        public async Task<IActionResult> CompanyDetails(int id)
        {
            var companyId = await _context.post_Jobs.Where(job => job.Id == id)
                .Select(job => job.applicationUserId).FirstOrDefaultAsync();
            return companyId == null ? NotFound() : RedirectToAction(nameof(DetailsCompany), new { id = companyId });
        }

        private static IQueryable<PostJob> ApplyJobFilters(IQueryable<PostJob> jobs, string job_name, string location, string experience, string salary)
        {
            if (!string.IsNullOrWhiteSpace(job_name))
            {
                var keyword = job_name.Trim();
                var findInternships = keyword.Equals("Intern", StringComparison.OrdinalIgnoreCase)
                    || keyword.Equals("Thực tập", StringComparison.OrdinalIgnoreCase)
                    || keyword.Equals("Thực tập sinh", StringComparison.OrdinalIgnoreCase);
                jobs = jobs.Where(p => (p.job_name != null && p.job_name.Contains(keyword))
                    || (p.required_skill != null && p.required_skill.Contains(keyword))
                    || (findInternships && p.employmentType == "Intern"));
            }

            if (!string.IsNullOrWhiteSpace(location))
            {
                jobs = jobs.Where(p => p.job_Location != null && p.job_Location.province_name != null && p.job_Location.province_name.Contains(location));
            }

            if (!string.IsNullOrWhiteSpace(experience))
            {
                jobs = jobs.Where(p => p.experience != null && p.experience.experience_name == experience);
            }

            if (!string.IsNullOrWhiteSpace(salary))
            {
                jobs = salary switch
                {
                    "Dưới 10 triệu" => jobs.Where(p => p.salary_min < 10),
                    "Dưới 15 triệu" => jobs.Where(p => p.salary_min < 15),
                    "10 - 15 triệu" => jobs.Where(p => p.salary_min <= 15 && p.salary_max >= 10),
                    "Dưới 20 triệu" => jobs.Where(p => p.salary_min < 20),
                    "15 - 20 triệu" => jobs.Where(p => p.salary_min <= 20 && p.salary_max >= 15),
                    "Dưới 25 triệu" => jobs.Where(p => p.salary_min < 25),
                    "20 - 25 triệu" => jobs.Where(p => p.salary_min <= 25 && p.salary_max >= 20),
                    "Dưới 30 triệu" => jobs.Where(p => p.salary_min < 30),
                    "25 - 30 triệu" => jobs.Where(p => p.salary_min <= 30 && p.salary_max >= 25),
                    "Dưới 35 triệu" => jobs.Where(p => p.salary_min < 35),
                    "30 - 35 triệu" => jobs.Where(p => p.salary_min <= 35 && p.salary_max >= 30),
                    "Dưới 40 triệu" => jobs.Where(p => p.salary_min < 40),
                    "35 - 40 triệu" => jobs.Where(p => p.salary_min <= 40 && p.salary_max >= 35),
                    "Trên 50 triệu" => jobs.Where(p => p.salary_max > 50),
                    _ => jobs
                };
            }

            return jobs;
        }

        private static bool IsDatabaseUnavailable(Exception ex)
        {
            var baseException = ex.GetBaseException();
            return baseException.GetType().Name == "SqlException";
        }

        private static string GetDatabaseUnavailableMessage()
        {
            return "Không thể kết nối SQL Server. Hãy bật service SQL Server (SQLEXPRESS) hoặc cập nhật chuỗi kết nối trong appsettings.json.";
        }
    }
}
