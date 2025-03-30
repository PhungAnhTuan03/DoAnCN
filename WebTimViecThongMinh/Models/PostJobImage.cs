using Microsoft.AspNetCore.Mvc;

namespace WebTimViecThongMinh.Models
{
    public class PostJobImage
    {
        public int Id { get; set; }
        public string? post_image_url { get; set; }
        public int post_JobId { get; set; }
        public PostJob? post_Job { get; set; }
    }
}
