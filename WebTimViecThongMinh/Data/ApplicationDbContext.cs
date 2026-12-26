using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc;
using System.Collections.Generic;
using WebTimViecThongMinh.Models;
using WebTimViecThongMinh.Models.Vnpay;

namespace WebTimViecThongMinh.Data
{
    public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }
        public DbSet<ApplicationUser> company_name {  get; set; }
        public DbSet<HiringNotice> HiringNotices { get; set; }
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
        public DbSet<PaymentOrder> PaymentOrders { get; set; }
        public DbSet<SavedJob> saved_Jobs { get; set; }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            builder.Entity<ApplyJob>().Property(a => a.Stage).IsConcurrencyToken();
            builder.Entity<HiringNotice>().HasIndex(n => new { n.Recipient, n.Id });
            builder.Entity<ApplyJob>().HasIndex(a => a.applicationUserId);
            builder.Entity<ApplyJob>()
                .HasIndex(a => new { a.applicationUserId, a.post_JobId })
                .IsUnique();

            var order = builder.Entity<PaymentOrder>();
            order.Property(o => o.Id).HasMaxLength(32);
            order.Property(o => o.TransactionNo).HasMaxLength(32);
            order.HasIndex(o => o.TransactionNo).IsUnique();
            order.HasOne<ApplicationUser>().WithMany().HasForeignKey(o => o.CompanyId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<SavedJob>()
                .HasIndex(savedJob => new { savedJob.ApplicationUserId, savedJob.PostJobId })
                .IsUnique();

            builder.Entity<SavedJob>()
                .HasOne(savedJob => savedJob.ApplicationUser)
                .WithMany()
                .HasForeignKey(savedJob => savedJob.ApplicationUserId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<SavedJob>()
                .HasOne(savedJob => savedJob.PostJob)
                .WithMany()
                .HasForeignKey(savedJob => savedJob.PostJobId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
