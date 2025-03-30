using Microsoft.AspNetCore.Mvc;

namespace WebTimViecThongMinh.Models
{
    public class UserImage
    {
        public int Id { get; set; }
        public string? applicationUser_image_url { get; set; }
        public string? applicationUserId { get; set; }
        public ApplicationUser? applicationUser { get; set; }
    }
}
