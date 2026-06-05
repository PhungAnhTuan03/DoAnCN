using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using WebTimViecThongMinh.Data;
using WebTimViecThongMinh.Models;
using WebTimViecThongMinh.Repositories;
using static Microsoft.EntityFrameworkCore.DbLoggerCategory;
using Azure;
using System.ComponentModel.Design;

namespace WebTimViecThongMinh.Controllers
{
    public class HomeController : Controller
    {
        private readonly ILocationRepository _locationRepository;
        private readonly IExperienceRepository _experience;
        private readonly IMajorRepository _major;
        private readonly ApplicationDbContext _context;
        private readonly IPostJobRepository _post_job;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IApplyJobRepository _apply_job;
        private readonly IUserRepository _user;
        public HomeController(ApplicationDbContext context,
           ILocationRepository locationRepository,
           IExperienceRepository experience,
           IMajorRepository major,
           IPostJobRepository post_job,
           IUserRepository user,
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
            _user = user;

        }   

        public async Task<IActionResult> Index(string job_name, string location, string experience, string salary, int pageNumber = 1)
        {
            int pageSize = 10;

            // Truy vấn dữ liệu PostJob từ cơ sở dữ liệu
            IQueryable<PostJob> query = _context.post_Jobs
                .AsNoTracking()
                .Include(b => b.job_Location)
                .Include(b => b.experience)
                .Include(b => b.applicationUser)
                .OrderByDescending(b => b.create_at);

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
                return View(paginatedPostJobs);
            }
            catch (Exception ex) when (IsDatabaseUnavailable(ex))
            {
                ViewBag.DatabaseError = GetDatabaseUnavailableMessage();
                return View(PaginatedList<PostJob>.Empty(pageNumber, pageSize));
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
        [HttpGet]
        public async Task<IActionResult> SearchJobs(string job_name, string location, string experience, string salary, int pageNumber = 1)
        {
            try
            {
                var jobs = _context.post_Jobs.AsNoTracking().AsQueryable();

                if (!string.IsNullOrEmpty(job_name))
                {
                    jobs = jobs.Where(p => p.job_name.Contains(job_name));
                }

                if (!string.IsNullOrEmpty(salary))
                {
                    switch (salary)
                    {
                        case "Dưới 10 triệu":
                            jobs = jobs.Where(p => p.salary_min < 10); // Thí dụ: Dưới 10 triệu
                            break;
                        case "Dưới 15 triệu":
                            jobs = jobs.Where(p => p.salary_min < 16); // Thí dụ: Dưới 16 triệu
                            break;
                        case "Dưới 20 triệu":
                            jobs = jobs.Where(p => p.salary_min < 21);
                            break;
                        case "Dưới 25 triệu":
                            jobs = jobs.Where(p => p.salary_min < 26);
                            break;
                        case "Dưới 30 triệu":
                            jobs = jobs.Where(p => p.salary_min < 31);
                            break;
                        case "Dưới 35 triệu":
                            jobs = jobs.Where(p => p.salary_min < 36);
                            break;
                        case "Dưới 40 triệu":
                            jobs = jobs.Where(p => p.salary_min < 41);
                            break;
                        case "Trên 50 triệu":
                            jobs = jobs.Where(p => p.salary_max > 50);
                            break;
                        default:
                            break;
                    }
                }

                if (!string.IsNullOrEmpty(location))
                {
                    jobs = jobs.Where(p => p.job_Location.province_name.Contains(location));
                }

                if (!string.IsNullOrEmpty(experience))
                {
                    jobs = jobs.Where(p => p.experience.experience_name.Contains(experience));
                }

                int pageSize = 10;

                var paginatedJobs = await PaginatedList<PostJob>.CreateAsync(jobs
                    .Include(b => b.job_Location)
                    .Include(b => b.experience)
                    .Include(b => b.applicationUser)
                    .OrderByDescending(b => b.create_at), pageNumber, pageSize);

                ViewBag.Count = paginatedJobs.Count;
                ViewBag.JobName = job_name;
                ViewBag.Location = location;
                return View(paginatedJobs);
            }
            catch (Exception ex) when (IsDatabaseUnavailable(ex))
            {
                ViewBag.Count = 0;
                ViewBag.JobName = job_name;
                ViewBag.Location = location;
                ViewBag.DatabaseError = GetDatabaseUnavailableMessage();
                return View(PaginatedList<PostJob>.Empty(pageNumber, 10));
            }
        }




        public async Task<IActionResult> ViewPost()
        {
            var post_jobs = _post_job.GetAllAsync();
            return View(await post_jobs);
        }



        public async Task<IActionResult> Details(int id)
        {
            var imagesUrls = await _context.post_Jobs_images
                .AsNoTracking()
                .Where(p => p.post_JobId == id)
                .Select(p => p.post_image_url)
                .ToListAsync();
            ViewBag.imagesUrls = imagesUrls;
            if (imagesUrls != null && imagesUrls.Any())
            {
                ViewBag.imagesUrls = imagesUrls;
            }
            else
            {
                ViewBag.imagesUrls = new List<string>(); // Gán một danh sách trống nếu không có ảnh nào
            }

            var post_job = await _post_job.GetByIdAsync(id);
            if (post_job == null)
            {
                return NotFound();
            }

            return View(post_job);
        }

        public async Task<IActionResult> ListJob(string job_name, string location, string experience, string salary, int pageNumber = 1)
        {
            try
            {
                var jobs = _context.post_Jobs.AsNoTracking().AsQueryable();

                if (!string.IsNullOrEmpty(job_name))
                {
                    jobs = jobs.Where(p => p.job_name.Contains(job_name));
                }

                if (!string.IsNullOrEmpty(salary))
                {
                    switch (salary)
                    {
                        case "Dưới 10 triệu":
                            jobs = jobs.Where(p => p.salary_min < 10); // Thí dụ: Dưới 10 triệu
                            break;
                        case "Dưới 15 triệu":
                            jobs = jobs.Where(p => p.salary_min < 16); // Thí dụ: Dưới 16 triệu
                            break;
                        case "Dưới 20 triệu":
                            jobs = jobs.Where(p => p.salary_min < 21);
                            break;
                        case "Dưới 25 triệu":
                            jobs = jobs.Where(p => p.salary_min < 26);
                            break;
                        case "Dưới 30 triệu":
                            jobs = jobs.Where(p => p.salary_min < 31);
                            break;
                        case "Dưới 35 triệu":
                            jobs = jobs.Where(p => p.salary_min < 36);
                            break;
                        case "Dưới 40 triệu":
                            jobs = jobs.Where(p => p.salary_min < 41);
                            break;
                        case "Trên 50 triệu":
                            jobs = jobs.Where(p => p.salary_max > 50);
                            break;
                        default:
                            break;
                    }
                }

                if (!string.IsNullOrEmpty(location))
                {
                    jobs = jobs.Where(p => p.job_Location.province_name.Contains(location));
                }

                if (!string.IsNullOrEmpty(experience))
                {
                    jobs = jobs.Where(p => p.experience.experience_name.Contains(experience));
                }

                int pageSize = 10;

                var paginatedJobs = await PaginatedList<PostJob>.CreateAsync(jobs
                    .Include(b => b.job_Location)
                    .Include(b => b.experience)
                    .Include(b => b.applicationUser)
                    .OrderByDescending(b => b.create_at), pageNumber, pageSize);

                ViewBag.JobName = job_name;
                ViewBag.Location = location;
                ViewBag.Experience = experience;
                ViewBag.Salary = salary;
                return View(paginatedJobs);
            }
            catch (Exception ex) when (IsDatabaseUnavailable(ex))
            {
                ViewBag.DatabaseError = GetDatabaseUnavailableMessage();
                return View(PaginatedList<PostJob>.Empty(pageNumber, 10));
            }
        }

        public async Task<IActionResult> ListCompany()
        {
            var listUser = await _user.GetAllCompanyAsync();
            return View(listUser);
        }

        private bool post_jobExists(int id)
        {
            return _context.post_Jobs.Any(e => e.Id == id);
        }

        public async Task<IActionResult> DetailsCompany(string id)
        {
            var find_user = await _user.GetByIdAsync(id);
            if (find_user != null)
            {
                ViewBag.CompanyJobs = await _context.post_Jobs
                    .AsNoTracking()
                    .Include(p => p.job_Location)
                    .Include(p => p.experience)
                    .Include(p => p.applicationUser)
                    .Where(p => p.applicationUserId == id)
                    .OrderByDescending(p => p.create_at)
                    .ToListAsync();
                return View(find_user);
            }
            else
            {
                return NotFound();
            }
        }



        public IActionResult CompanyDetails(int id)
        {
            var jobPosts = _context.post_Jobs.Where(j => j.Id == id);
            return View(jobPosts);
        }

        private static IQueryable<PostJob> ApplyJobFilters(IQueryable<PostJob> jobs, string job_name, string location, string experience, string salary)
        {
            if (!string.IsNullOrWhiteSpace(job_name))
            {
                jobs = jobs.Where(p => p.job_name.Contains(job_name));
            }

            if (!string.IsNullOrWhiteSpace(location))
            {
                jobs = jobs.Where(p => p.job_Location != null && p.job_Location.province_name.Contains(location));
            }

            if (!string.IsNullOrWhiteSpace(experience))
            {
                jobs = jobs.Where(p => p.experience != null && p.experience.experience_name.Contains(experience));
            }

            if (!string.IsNullOrWhiteSpace(salary))
            {
                jobs = salary switch
                {
                    "Dưới 10 triệu" => jobs.Where(p => p.salary_min < 10),
                    "Dưới 15 triệu" or "10 - 15 triệu" => jobs.Where(p => p.salary_min < 16),
                    "Dưới 20 triệu" or "15 - 20 triệu" => jobs.Where(p => p.salary_min < 21),
                    "Dưới 25 triệu" or "20 - 25 triệu" => jobs.Where(p => p.salary_min < 26),
                    "Dưới 30 triệu" or "25 - 30 triệu" => jobs.Where(p => p.salary_min < 31),
                    "Dưới 35 triệu" or "30 - 35 triệu" => jobs.Where(p => p.salary_min < 36),
                    "Dưới 40 triệu" or "35 - 40 triệu" => jobs.Where(p => p.salary_min < 41),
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
