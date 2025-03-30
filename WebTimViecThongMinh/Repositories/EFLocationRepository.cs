using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebTimViecThongMinh.Data;
using WebTimViecThongMinh.Models;

namespace WebTimViecThongMinh.Repositories
{
    public class EFLocationRepository : ILocationRepository
    {
        private readonly ApplicationDbContext _context;
        public EFLocationRepository(ApplicationDbContext context)
        {
            _context = context;
        }
        public async Task<IEnumerable<JobLocation>> GetAllAsync()
            {
                return await _context.job_location
                                     .OrderBy(j => j.province_name) // Sắp xếp theo tên tỉnh
                                     .AsNoTracking()
                                     .ToListAsync();
            }
    }
}
