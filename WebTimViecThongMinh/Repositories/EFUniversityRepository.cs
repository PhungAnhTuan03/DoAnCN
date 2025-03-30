using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebTimViecThongMinh.Data;
using WebTimViecThongMinh.Models;

namespace WebTimViecThongMinh.Repositories
{
    public class EFUniversityRepository : IUniversity
    {
        private readonly ApplicationDbContext _context;
        public EFUniversityRepository(ApplicationDbContext context)
        {
            _context = context;
        }
        public async Task<IEnumerable<University>> GetAllAsync()
        {
            return await _context.universities.ToListAsync();
        }
    }
}
