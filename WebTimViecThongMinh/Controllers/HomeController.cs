using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using WebTimViecThongMinh.Session;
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

        public async Task<IActionResult> Index(int pageNumber = 1)
        {
            int pageSize = 10;

            // Lấy danh sách kinh nghiệm và địa điểm
            var exps = await _experience.GetAllAsync();
            var locations = await _locationRepository.GetAllAsync();

            // Sắp xếp danh sách địa điểm theo tên tỉnh/ thành phố từ A đến Z
            var sortedLocations = locations.OrderBy(loc => loc.province_name).ToList();

            // Gán danh sách địa điểm vào ViewBag.Locations
            ViewBag.Locations = new SelectList(sortedLocations, "Id", "province_name");

            // Truy vấn dữ liệu PostJob từ cơ sở dữ liệu
            IQueryable<PostJob> query = _context.post_Jobs
                .Include(b => b.job_Location)
                .Include(b => b.major)
                .Include(b => b.applyJobs)
                .Include(b => b.experience)
                .Include(b => b.applicationUser);

            // Tạo danh sách phân trang cho các công việc đã đăng
            var paginatedPostJobs = await PaginatedList<PostJob>.CreateAsync(query, pageNumber, pageSize);

            return View(paginatedPostJobs);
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
                var jobs = _context.post_Jobs.AsQueryable();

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
                    .Include(b => b.major)
                    .Include(b => b.applyJobs)
                    .Include(b => b.experience)
                    .Include(b => b.applicationUser), pageNumber, pageSize);

                return View(paginatedJobs);
            }
            catch (Exception ex)
            {
                return BadRequest(ex.Message);
            }
        }




        public async Task<IActionResult> ViewPost()
        {
            var post_jobs = _post_job.GetAllAsync();
            return View(await post_jobs);
        }



        public async Task<IActionResult> Details(int id)
        {
            if (id == null)
            {
                return NotFound();
            }
            var imagesUrls = _context.post_Jobs_images.Where(p => p.post_Job.Id == id).Select(p => p.post_image_url).ToList();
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
                var jobs = _context.post_Jobs.AsQueryable();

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
                    .Include(b => b.major)
                    .Include(b => b.applyJobs)
                    .Include(b => b.experience)
                    .Include(b => b.applicationUser), pageNumber, pageSize);

                return View(paginatedJobs);
            }
            catch (Exception ex)
            {
                return BadRequest(ex.Message);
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
    }
}
