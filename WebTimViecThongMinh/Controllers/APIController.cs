using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebTimViecThongMinh.Data;
using WebTimViecThongMinh.Dto;
using WebTimViecThongMinh.Models;
using WebTimViecThongMinh.Repositories;

namespace WebTimViecThongMinh.Controllers
{
    [Route("api/Jobs")]
    [ApiController]
    public class APIController : ControllerBase
    {
        private readonly IPostJobRepository _postJob;
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IVnPayRepository _vpnPayRepository;
        public APIController(IPostJobRepository postJob,
               ApplicationDbContext context,
               UserManager<ApplicationUser> userManager,
               IVnPayRepository vpnPayRepository)
        {
            _postJob = postJob;
            _context = context;
            _userManager = userManager;
            _vpnPayRepository = vpnPayRepository;
        }

        // GET: api/Jobs
        [HttpGet]
        public async Task<ActionResult<IEnumerable<PostJobDto>>> GetJobs()
        {
            try
            {
                var jobs = await _postJob.GetAllJobAPIAsync();
                return Ok(jobs);
            }
            catch (Exception ex) when (IsDatabaseUnavailable(ex))
            {
                return StatusCode(StatusCodes.Status503ServiceUnavailable, new
                {
                    message = "Không thể kết nối SQL Server. Hãy bật service SQL Server (SQLEXPRESS) hoặc cập nhật chuỗi kết nối."
                });
            }
        }


        // GET: api/Jobs/5
        [HttpGet("{id:int}")]
        public async Task<ActionResult<PostJobDto>> GetJob(int id)
        {
            var job = await _postJob.GetJobAPIAsync(id);
            return job == null ? NotFound() : Ok(job);
        }


        // GET: api/Jobs/MonthlyStats
        [Authorize(Roles = SD.Role_Admin)]
        [HttpGet("MonthlyStats")]
        public async Task<ActionResult<IEnumerable<int>>> GetJobStatsByMonth()
        {
            var find_company = await _userManager.GetUserAsync(User);
            if (find_company == null)
            {
                return NotFound("Chưa đăng nhập");
            }

            var currentYear = DateTime.Now.Year;
            var monthlyJobCounts = Enumerable.Range(1, 12).Select(month => 0).ToList();
            var monthlyStats = await _context.post_Jobs
                .AsNoTracking()
                .Where(job => job.create_at.HasValue && job.create_at.Value.Year == currentYear)
                .GroupBy(job => job.create_at!.Value.Month)
                .Select(group => new
                {
                    Month = group.Key,
                    JobCount = group.Count()
                })
                .ToListAsync();

            // Cập nhật danh sách 12 tháng với dữ liệu thực tế từ monthlyStats
            foreach (var stat in monthlyStats)
            {
                monthlyJobCounts[stat.Month - 1] = stat.JobCount;
            }

            // Trả về danh sách số lượng công việc theo từng tháng
            return Ok(monthlyJobCounts);
        }


        // GET: api/Jobs/MonthlyStatsCompany
        [Authorize(Roles = SD.Role_Company)]
        [HttpGet("MonthlyStatsCompany")]
        public async Task<ActionResult<IEnumerable<int>>> GetJobStatsByMonthCompany()
        {
            var find_company = await _userManager.GetUserAsync(User);

            if (find_company == null)
            {
                return NotFound("Chưa đăng nhập");
            }

            var currentYear = DateTime.Now.Year;
            var monthlyJobCounts = Enumerable.Range(1, 12).Select(month => 0).ToList();
            var monthlyStats = await _context.post_Jobs
                .AsNoTracking()
                .Where(job => job.applicationUserId == find_company.Id
                    && job.create_at.HasValue
                    && job.create_at.Value.Year == currentYear)
                .GroupBy(job => job.create_at!.Value.Month)
                .Select(group => new
                {
                    Month = group.Key,
                    JobCount = group.Count()
                })
                .ToListAsync();

            // Cập nhật danh sách 12 tháng với dữ liệu thực tế từ monthlyStats
            foreach (var stat in monthlyStats)
            {
                monthlyJobCounts[stat.Month - 1] = stat.JobCount;
            }

            // Trả về danh sách số lượng công việc theo từng tháng
            return Ok(monthlyJobCounts);
        }

        // GET: api/Jobs/MonthlyDeposits
        [Authorize(Roles = SD.Role_Admin)]
        [HttpGet("MonthlyDeposits")]
        public async Task<ActionResult<IEnumerable<int>>> GetMonthlyDeposits()
        {
            var currentYear = DateTime.Now.Year;
            var monthlyDeposits = await _context.vnpays
                .AsNoTracking()
                .Where(t => t.create_at.HasValue && t.create_at.Value.Year == currentYear)
                .GroupBy(t => t.create_at!.Value.Month)
                .Select(group => new
                {
                    Month = group.Key,
                    TotalAmount = group.Sum(t => t.Amount)
                })
                .OrderBy(stat => stat.Month)
                .ToListAsync();

            // Tạo mảng số tiền nạp theo tháng, nếu tháng không có giao dịch thì trả về 0
            var monthlyAmounts = Enumerable.Range(1, 12).Select(month =>
                monthlyDeposits.FirstOrDefault(m => m.Month == month)?.TotalAmount ?? 0
            ).ToList();

            // Trả về mảng số tiền đã nạp theo tháng
            return Ok(monthlyAmounts);
        }
        // GET: api/Jobs/MonthlyDepositsCompany
        [Authorize(Roles = SD.Role_Company)]
        [HttpGet("MonthlyDepositsCompany")]
        public async Task<ActionResult<IEnumerable<int>>> GetMonthlyDepositsCompany()
        {
            var find_company = await _userManager.GetUserAsync(User); // Lấy thông tin công ty đang đăng nhập

            if (find_company == null)
            {
                return NotFound("Chưa đăng nhập");
            }

            var currentYear = DateTime.Now.Year;
            var monthlyDeposits = await _context.vnpays
                .AsNoTracking()
                .Where(t => t.applicationUserId == find_company.Id
                    && t.create_at.HasValue
                    && t.create_at.Value.Year == currentYear)
                .GroupBy(t => t.create_at!.Value.Month)
                .Select(group => new
                {
                    Month = group.Key,
                    TotalAmount = group.Sum(t => t.Amount)
                })
                .OrderBy(stat => stat.Month)
                .ToListAsync();

            // Tạo mảng số tiền nạp theo tháng, nếu tháng không có giao dịch thì trả về 0
            var monthlyAmounts = Enumerable.Range(1, 12).Select(month =>
                monthlyDeposits.FirstOrDefault(m => m.Month == month)?.TotalAmount ?? 0
            ).ToList();

            // Trả về mảng số tiền đã nạp theo tháng
            return Ok(monthlyAmounts);
        }

    private static bool IsDatabaseUnavailable(Exception ex)
    {
        var baseException = ex.GetBaseException();
        return baseException.GetType().Name == "SqlException";
    }

    }

}
