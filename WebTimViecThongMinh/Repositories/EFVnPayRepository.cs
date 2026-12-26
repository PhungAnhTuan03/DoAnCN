using Microsoft.EntityFrameworkCore;
using WebTimViecThongMinh.Data;
using WebTimViecThongMinh.Models;

namespace WebTimViecThongMinh.Repositories;

public class EFVnPayRepository(ApplicationDbContext db) : IVnPayRepository
{
    public async Task<IEnumerable<VnpayModel>> GetAllHistoryPayByIdCompany(string companyId) =>
        await db.vnpays.AsNoTracking().Where(v => v.applicationUserId == companyId)
            .OrderByDescending(v => v.create_at).ToListAsync();

    public Task<VnpayModel?> GetHistoryById(int id, string companyId) =>
        db.vnpays.AsNoTracking().SingleOrDefaultAsync(v => v.Id == id && v.applicationUserId == companyId);

    public async Task<decimal> TotalMoneyByCompanyId(string companyId) =>
        (decimal)(await db.vnpays.Where(v => v.applicationUserId == companyId).SumAsync(v => v.Amount) ?? 0);

    public async Task<decimal> TotalMoneyByAdmin() =>
        (decimal)(await db.vnpays.SumAsync(v => v.Amount) ?? 0);
}
