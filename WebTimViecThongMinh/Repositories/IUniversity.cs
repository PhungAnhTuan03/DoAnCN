using Microsoft.AspNetCore.Mvc;
using WebTimViecThongMinh.Models;

namespace WebTimViecThongMinh.Repositories
{
    public interface IUniversity
    {
        Task<IEnumerable<University>> GetAllAsync();
    }
}
