using WebTimViecThongMinh.Models;

namespace WebTimViecThongMinh.Repositories;

public interface IVnPayRepository
{
    Task<decimal> TotalMoneyByAdmin();
    Task<decimal> TotalMoneyByCompanyId(string companyId);
    Task<IEnumerable<VnpayModel>> GetAllHistoryPayByIdCompany(string companyId);
    Task<VnpayModel?> GetHistoryById(int id, string companyId);
}
