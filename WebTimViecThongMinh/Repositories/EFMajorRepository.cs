using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebTimViecThongMinh.Data;
using WebTimViecThongMinh.Models;

namespace WebTimViecThongMinh.Repositories
{
    public class EFMajorRepository : IMajorRepository
    {
        private readonly ApplicationDbContext _context;
        public EFMajorRepository(ApplicationDbContext context)
        {
            _context = context;
        }
        public async Task<IEnumerable<Major>> GetAllAsync()
        {
            return await _context.majors
                              .OrderBy(j => j.major_name) // Sắp xếp theo tên tỉnh
                              .AsNoTracking()
                              .ToListAsync();
        }
    }
}
