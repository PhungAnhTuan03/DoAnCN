using Microsoft.EntityFrameworkCore;
using WebTimViecThongMinh.Data;
using WebTimViecThongMinh.Dto;
using WebTimViecThongMinh.Models;
using WebTimViecThongMinh.Repositories;

namespace WebTimViecThongMinh.Repositories
{
    public class EFPostJobRepository : IPostJobRepository
    {
        private readonly ApplicationDbContext _context;
        public EFPostJobRepository(ApplicationDbContext context)
        {
            _context = context;
        }
        public async Task<IEnumerable<PostJob>> GetAllAsync()
        {
            return await _context.post_Jobs
                .AsNoTracking()
                .Include(b => b.job_Location)
                .Include(b => b.major)
                .Include(b => b.applyJobs)
                .Include(b => b.experience)
                .Include(b => b.applicationUser)
                .OrderByDescending(b => b.create_at).ThenByDescending(b => b.Id)
                .ToListAsync();
        }

        public async Task<IEnumerable<PostJob>> GetAllByCompanyIdAsync(string id)
        {
            return await _context.post_Jobs
                .AsNoTracking()
                .Include(b => b.job_Location)
                .Include(b => b.major)
                .Include(b => b.applyJobs)
                .Include(b => b.experience)
                .Include(b => b.applicationUser)
                .Where(b => b.applicationUserId == id)
                .OrderByDescending(b => b.create_at).ThenByDescending(b => b.Id)
                .ToListAsync();
        }

        public async Task<List<PostJob>> GetRelatedAsync(PostJob source)
        {
            var today = DateTime.Today;
            var major = source.majorId;
            var location = source.job_LocationId;
            var type = source.employmentType;
            return await _context.post_Jobs.AsNoTracking()
                .Include(j => j.applicationUser)
                .Include(j => j.job_Location)
                .Where(j => j.Id != source.Id && j.is_active == 1 && j.applicationUserId != null
                    && (!j.apply_date.HasValue || j.apply_date >= today)
                    && ((major != null && j.majorId == major) ||
                        (location != null && j.job_LocationId == location && type != null && j.employmentType == type)))
                .OrderByDescending(j => (major != null && j.majorId == major ? 3 : 0)
                    + (location != null && j.job_LocationId == location ? 2 : 0)
                    + (type != null && j.employmentType == type ? 1 : 0))
                .ThenByDescending(j => j.create_at).ThenByDescending(j => j.Id)
                .Take(3).ToListAsync();
        }


        public async Task<PostJob?> GetByIdAsync(int id)
        {
            return await _context.post_Jobs
                .Include(b => b.job_Location)
                .Include(b => b.major)
                .Include(b => b.experience)
                .Include(b => b.applyJobs)
                .Include(b => b.applicationUser)
                .Include(b => b.post_Job_Images)
                .AsSplitQuery()
                .FirstOrDefaultAsync(b => b.Id == id);
        }

        public async Task AddAsync(PostJob post_Job)
        {
            _context.post_Jobs.Add(post_Job);
            await _context.SaveChangesAsync();
        }

        public async Task UpdateAsync(PostJob post_Job)
        {
            _context.post_Jobs.Update(post_Job);
            await _context.SaveChangesAsync();
        }

        public async Task DeleteAsync(int id)
        {
            var post_Job = await _context.post_Jobs.FindAsync(id);
            if (post_Job != null)
            {
                _context.post_Jobs.Remove(post_Job);
                await _context.SaveChangesAsync();
            }
        }

        public async Task<int> CountAllPostByIdCompany(string idCompany)
        {
            // Lọc các bài đăng thuộc công ty có mã idCompany
            var count = await _context.post_Jobs
                .Where(p => p.applicationUserId == idCompany)
                .CountAsync();

            return count; // Trả về tổng số bài đăng
        }


        public async Task<int> CountAllPostByAdmin()
        {
            // Đếm toàn bộ bài đăng trong hệ thống
            var count = await _context.post_Jobs.CountAsync();
            return count; // Trả về tổng số bài đăng
        }

        public async Task<int> CountBaiTuyenDungAsync()
        {
            return await _context.post_Jobs.CountAsync();
        }
        public async Task<IEnumerable<PostJobDto>> GetAllJobAPIAsync() =>
            await PublicJobs().ToListAsync();

        public Task<PostJobDto?> GetJobAPIAsync(int id) =>
            PublicJobs().FirstOrDefaultAsync(job => job.Id == id);

        private IQueryable<PostJobDto> PublicJobs()
        {
            return _context.post_Jobs
                .AsNoTracking()
                .OrderByDescending(b => b.create_at).ThenByDescending(b => b.Id)
                .Select(postJob => new PostJobDto
                {
                    Id = postJob.Id,
                    Title = postJob.job_name,
                    experience = postJob.experience != null ? postJob.experience.experience_name : null,
                    company_name = postJob.applicationUser != null ? postJob.applicationUser.company_name : null,
                    max_salary = postJob.salary_max != null ? postJob.salary_max.ToString() : null,
                    created_at = postJob.create_at,
                    companyId = postJob.applicationUserId,
                    required_skill = postJob.required_skill ?? string.Empty,
                    detail_location = postJob.detail_location ?? string.Empty,
                    employmentType = postJob.employmentType ?? string.Empty,
                    Description = postJob.job_description ?? string.Empty,
                    benefit = postJob.benefit ?? string.Empty,
                    image_Url = postJob.applicationUser != null ? (postJob.applicationUser.image_url ?? string.Empty) : string.Empty,
                    urlImages = postJob.post_Job_Images
                        .Where(img => img.post_image_url != null)
                        .Select(img => img.post_image_url!)
                        .ToList()
                });
        }

    }
}
