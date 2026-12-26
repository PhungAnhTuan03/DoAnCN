using Microsoft.EntityFrameworkCore;
using WebTimViecThongMinh.Data;
using WebTimViecThongMinh.Models;
using WebTimViecThongMinh.Repositories;

namespace WebTimViecThongMinh.Repositories
{
    public class EFApply_job : IApplyJobRepository
    {
        private readonly ApplicationDbContext _context;
        public EFApply_job(ApplicationDbContext context)
        {
            _context = context;
        }
        public async Task<IEnumerable<ApplyJob>> GetAllAsync()
        {
            return await _context.apply_Jobs
                .AsNoTracking()
                .Include(b => b.post_Job)
                .Include(b => b.applicationUser)
                .OrderByDescending(b => b.create_at)
                .ToListAsync();
        }


        public async Task<IEnumerable<ApplyJob>> GetAllApplyByUserIdAsync(string id)
        {
            //bao gồm danh mục, nếu không có sẽ ko ra danh mục
            var applicationDbContext = await _context.apply_Jobs
                .AsNoTracking()
                .Include(b => b.post_Job)
                .Include(b => b.applicationUser)
                .Where(b => b.applicationUserId == id)
                .OrderByDescending(b => b.create_at)
                .ToListAsync();

            return applicationDbContext;
        }

        public async Task<IEnumerable<ApplyJob>> GetAllApplyByCompanyIdAsync(string id)
        {
            //bao gồm danh mục, nếu không có sẽ ko ra danh mục
            var applicationDbContext = await _context.apply_Jobs
                .AsNoTracking()
                .Include(b => b.post_Job)
                    .ThenInclude(p => p!.applicationUser)
                .Include(b => b.applicationUser)
                .Where(b => b.application_userId == id)
                .OrderByDescending(b => b.create_at)
                .ToListAsync();

            return applicationDbContext;
        }


        public async Task<ApplyJob?> GetByIdAsync(int id)
        {
            return await _context.apply_Jobs
                .Include(b => b.post_Job)
                    .ThenInclude(p => p!.applicationUser)
                .Include(b => b.applicationUser)
                .FirstOrDefaultAsync(b => b.Id == id);
        }

        public async Task AddAsync(ApplyJob apply_Job)
        {
            _context.apply_Jobs.Add(apply_Job);
            await _context.SaveChangesAsync();
        }

        public async Task UpdateAsync(ApplyJob apply_Job)
        {
            _context.Entry(apply_Job).Property(a => a.Feedback).IsModified = true;
            _context.Entry(apply_Job).Property(a => a.update_at).IsModified = true;
            await _context.SaveChangesAsync();
        }

        public async Task DeleteAsync(int id)
        {
            var apply_Job = await _context.apply_Jobs.FindAsync(id);
            if (apply_Job != null)
            {
                _context.apply_Jobs.Remove(apply_Job);
                await _context.SaveChangesAsync();
            }
        }
        public async Task<int> CountAllJobSeekerByIdCompany(string idCompany)
        {
            // Lọc danh sách các đơn ứng tuyển thuộc công ty có idCompany
            var count = await _context.apply_Jobs
                .Where(j => j.application_userId == idCompany)
                .CountAsync();

            return count; // Trả về tổng số ứng viên
        }

        public async Task<int> CountAllJobSeekerByIdAdmin()
        {
            // Đếm tất cả các đơn ứng tuyển trong hệ thống
            var count = await _context.apply_Jobs.CountAsync();
            return count; // Trả về tổng số ứng viên
        }

        public async Task<int> CountAllunapprovedByIdCompany(string idCompany)
        {
            // Lọc các đơn ứng tuyển của công ty có `feedback == null`
            var count = await _context.apply_Jobs
                .Where(j => j.application_userId == idCompany && j.Feedback == null)
                .CountAsync();

            return count; // Trả về số lượng chưa được duyệt
        }

        public async Task<int> CountAllunapprovedByIdAdmin()
        {
            // Đếm tất cả các đơn ứng tuyển trong hệ thống có `feedback == null`
            var count = await _context.apply_Jobs
                .Where(j => j.Feedback == null)
                .CountAsync();

            return count; // Trả về số lượng chưa được duyệt
        }
        public async Task<int> CountUngTuyenAsync()
        {
            return await _context.apply_Jobs.CountAsync();
        }

    }
}
