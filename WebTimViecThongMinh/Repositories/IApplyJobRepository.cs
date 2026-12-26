using WebTimViecThongMinh.Models;

namespace WebTimViecThongMinh.Repositories
{
    public interface IApplyJobRepository
    {
        Task<IEnumerable<ApplyJob>> GetAllAsync();
        Task<ApplyJob?> GetByIdAsync(int id);
        Task<int> CountAllJobSeekerByIdCompany(string id);
        Task<int> CountAllJobSeekerByIdAdmin();
        Task<int> CountAllunapprovedByIdCompany(string idCompany);
        Task<int> CountAllunapprovedByIdAdmin();
        Task<IEnumerable<ApplyJob>> GetAllApplyByUserIdAsync(string id);
        Task<IEnumerable<ApplyJob>> GetAllApplyByCompanyIdAsync(string id);
        Task AddAsync(ApplyJob apply_Job);
        Task UpdateAsync(ApplyJob apply_Job);
        Task DeleteAsync(int id);
        Task<int> CountUngTuyenAsync();
    }
}
