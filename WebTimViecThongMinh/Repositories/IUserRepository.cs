using Microsoft.AspNetCore.Mvc;
using WebTimViecThongMinh.Models;

namespace WebTimViecThongMinh.Repositories
{
    public interface IUserRepository
    {
        Task<IEnumerable<ApplicationUser>> GetAllAsync();
        Task<IEnumerable<ApplicationUser>> GetAllCompanyAsync();
        Task<ApplicationUser?> GetByIdAsync(string id);
        Task DeleteAsync(string id);
        Task<int> CountUsersAsync();
        Task<int> CountUsersInRoleNTDAsync();
        Task<int> CountUsersInRoleUVAsync();
    }
}
