using Microsoft.AspNetCore.Mvc;

namespace WebTimViecThongMinh.Models
{
    public class Experience
    {
        public int Id { get; set; }
        public string? experience_name { get; set; }
        public List<PostJob>? post_Jobs { get; set; }
    }
}
