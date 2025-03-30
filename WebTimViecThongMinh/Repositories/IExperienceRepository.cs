using Microsoft.AspNetCore.Mvc;
using WebTimViecThongMinh.Models;

namespace WebTimViecThongMinh.Repositories
{
    public interface IExperienceRepository
    {
        Task<IEnumerable<Experience>> GetAllAsync();
    }
}
