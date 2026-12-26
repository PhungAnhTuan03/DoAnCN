using Microsoft.AspNetCore.Mvc;

namespace WebTimViecThongMinh.Dto
{
    public class PostJobDto
    {
        public int Id { get; set; }
        public string? Title { get; set; }
        public string? experience { get; set; }
        public string? company_name { get; set; }
        public string? max_salary { get; set; }
        public DateTime? created_at { get; set; }
        public string? companyId { get; set; }
        public required string required_skill { get; set; }
        public required string detail_location { get; set; }
        public required string employmentType { get; set; }
        public required string Description { get; set; }
        public required string benefit { get; set; }
        public required string image_Url { get; set; }

        // Add this property to hold the image URLs
        public required List<string> urlImages { get; set; } // List of image URLs
    }
}

