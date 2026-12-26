using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using WebTimViecThongMinh.Models;

namespace WebTimViecThongMinh.Data;

internal static class DatabaseInitializer
{
    public static async Task InitializeAsync(IServiceProvider services)
    {
        var db = services.GetRequiredService<ApplicationDbContext>();
        await db.Database.MigrateAsync();

        var roles = services.GetRequiredService<RoleManager<IdentityRole>>();
        foreach (var name in new[] { SD.Role_User, SD.Role_Company, SD.Role_Admin })
        {
            if (await roles.RoleExistsAsync(name)) continue;
            var result = await roles.CreateAsync(new IdentityRole(name));
            if (!result.Succeeded)
                throw new InvalidOperationException(string.Join(", ", result.Errors.Select(e => e.Description)));
        }

        // Chỉ khởi tạo các danh mục trống bằng các lựa chọn có sẵn trên giao diện.
        if (!await db.job_location.AnyAsync())
        {
            string[] locations = ["Hà Nội", "Hồ Chí Minh", "Đà Nẵng", "Hải Phòng", "Cần Thơ", "Bắc Ninh", "Đồng Nai"];
            db.job_location.AddRange(locations.Select(name => new JobLocation { province_name = name }));
        }
        if (!await db.experience.AnyAsync())
        {
            string[] levels = ["Không yêu cầu kinh nghiệm", "Dưới 1 năm", "1 năm", "2 năm", "3 năm", "4 năm", "5 năm", "Trên 5 năm"];
            db.experience.AddRange(levels.Select(name => new Experience { experience_name = name }));
        }
        if (!await db.majors.AnyAsync())
        {
            string[] majors = ["Công nghệ thông tin", "Hệ thống thông tin", "Trí tuệ nhân tạo", "Công nghệ phần mềm"];
            db.majors.AddRange(majors.Select(name => new Major { major_name = name }));
        }
        if (!await db.universities.AnyAsync())
        {
            string[] schools = ["ĐH Công nghệ thông tin ĐHQG", "ĐH HUTECH", "ĐH Khoa Học Tự Nhiên", "ĐH Thương Mại"];
            db.universities.AddRange(schools.Select(name => new University { university_name = name }));
        }
        await db.SaveChangesAsync();
    }
}
