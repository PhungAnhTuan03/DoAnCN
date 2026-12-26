using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations.Schema;
using System.ComponentModel.DataAnnotations;

namespace WebTimViecThongMinh.Models
{
    public class CartItem
    {
        public int PostJobId { get; set; }
        public string? JobName { get; set; }
        public string? CompanyName { get; set; }
        public string? ProvinceName { get; set; }
        public int? SalaryMin { get; set; }
        public int? SalaryMax { get; set; }
        public string? EmployerType { get; set; }
        public DateTime? ApplyDate { get; set; }
        public bool Active { get; set; }
        public JobAvailability Availability => new(PostJobId, ApplyDate, Active);
        public string? imageUrl { get; set; }

    }
}
