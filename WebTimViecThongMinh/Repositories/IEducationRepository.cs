using WebTimViecThongMinh.Models;

namespace WebTimViecThongMinh.Repositories
{
    public interface IEducationRepository
    {
        Task<IEnumerable<Education>> GetAllAsync();
        Task<IEnumerable<Education>> GetByIdUserAsync(string id);
        Task<Education?> GetByIdAsync(int id);
        Task AddAsync(Education education);
        Task UpdateAsync(Education education);
        Task DeleteAsync(int id);
    }
}
