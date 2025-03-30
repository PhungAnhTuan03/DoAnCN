using Microsoft.AspNetCore.Mvc;

namespace WebTimViecThongMinh.Models
{
    public class University
    {
        public int Id { get; set; }
        public string? university_name { get; set; }
        public List<Education>? educations { get; set; }
    }
}
