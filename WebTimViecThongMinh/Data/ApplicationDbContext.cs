using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc;
using System.Collections.Generic;
using WebTimViecThongMinh.Models;

namespace WebTimViecThongMinh.Data
{
    public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }
        public DbSet<ApplicationUser> company_name {  get; set; }
        public DbSet<ApplyJob> apply_Jobs { get; set; }
        public DbSet<UserImage> company_image { get; set; }
        public DbSet<Education> educations { get; set; }
        public DbSet<JobLocation> job_location { get; set; }
        public DbSet<Experience> experience { get; set; }
        public DbSet<Major> majors { get; set; }
        public DbSet<PostJob> post_Jobs { get; set; }
        public DbSet<PostJobImage> post_Jobs_images { get; set; }
        public DbSet<University> universities { get; set; }
        //Luu bảng vnpay
        public DbSet<VnpayModel> vnpays { get; set; }

    }
}
