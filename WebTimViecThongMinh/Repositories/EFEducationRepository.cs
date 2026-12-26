using Microsoft.EntityFrameworkCore;
using WebTimViecThongMinh.Data;
using WebTimViecThongMinh.Models;
using WebTimViecThongMinh.Repositories;

namespace WebTimViecThongMinh.Repositories
{
    public class EFEducationRepository : IEducationRepository
    {
        private readonly ApplicationDbContext _context;
        public EFEducationRepository(ApplicationDbContext context)
        {
            _context = context;
        }
        public async Task<IEnumerable<Education>> GetAllAsync()
        {
            return await _context.educations
                .Include(b => b.Major)
                .Include(b => b.university)
                .Include(b => b.applicationUser)
                .ToListAsync();

        }
        public async Task<Education?> GetByIdAsync(int id)
        {
            return await _context.educations
                .Include(b => b.Major)
                .Include(b => b.university)
                .Include(b => b.applicationUser)
                .FirstOrDefaultAsync(b => b.Id == id);
        }


        public async Task<IEnumerable<Education>> GetByIdUserAsync(string id)
        {
            var educations = await _context.educations
                .Include(b => b.Major)
                .Include(b => b.university)
                .Include(b => b.applicationUser)
                .Where(b => b.applicationUserId == id)
                .ToListAsync();

            return educations;
        }



        public async Task AddAsync(Education education)
        {
            _context.educations.Add(education);
            await _context.SaveChangesAsync();
        }

        public async Task UpdateAsync(Education education)
        {
            _context.educations.Update(education);
            await _context.SaveChangesAsync();
        }

        public async Task DeleteAsync(int id)
        {
            var education = await _context.educations.FindAsync(id);
            if (education == null) return;
            _context.educations.Remove(education);
            await _context.SaveChangesAsync();
        }

    }
}
