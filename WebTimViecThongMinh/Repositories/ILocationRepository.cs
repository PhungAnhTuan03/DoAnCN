using Microsoft.AspNetCore.Mvc;
using WebTimViecThongMinh.Models;

namespace WebTimViecThongMinh.Repositories
{
    public interface ILocationRepository
    {
        Task<IEnumerable<JobLocation>> GetAllAsync();
    }
}
