using Microsoft.AspNetCore.Mvc;
using WebTimViecThongMinh.Models;

namespace WebTimViecThongMinh.Repositories
{
    public interface IMajorRepository
    {
        Task<IEnumerable<Major>> GetAllAsync();
    }
}
