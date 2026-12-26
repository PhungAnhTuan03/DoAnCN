using WebTimViecThongMinh.Dto;
using WebTimViecThongMinh.Models;

namespace WebTimViecThongMinh.Repositories
{
    public interface IPostJobRepository
    {
        Task<IEnumerable<PostJob>> GetAllAsync();
        Task<IEnumerable<PostJob>> GetAllByCompanyIdAsync(string id);
        Task<List<PostJob>> GetRelatedAsync(PostJob source);
        Task<PostJob?> GetByIdAsync(int id);
        Task<int> CountAllPostByIdCompany(string idCompany);
        Task<int> CountAllPostByAdmin();
        Task AddAsync(PostJob post_Job);
        Task UpdateAsync(PostJob post_Job);
        Task DeleteAsync(int id);
        Task<IEnumerable<PostJobDto>> GetAllJobAPIAsync();
        Task<PostJobDto?> GetJobAPIAsync(int id);
        Task<int> CountBaiTuyenDungAsync();
    }
}
