using System.ComponentModel.DataAnnotations;

namespace WebTimViecThongMinh.Models
{
    public class SavedJob
    {
        public int Id { get; set; }

        [Required]
        public string ApplicationUserId { get; set; } = string.Empty;

        public int PostJobId { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        public ApplicationUser? ApplicationUser { get; set; }

        public PostJob? PostJob { get; set; }
    }
}
