using System.ComponentModel.DataAnnotations;

namespace TechnicalTest.Application.DTOs
{
    public class UpdateProjectRequest
    {
        [Required]
        [StringLength(100)]
        public string Name { get; set; } = string.Empty;

        [StringLength(500)]
        public string Description { get; set; } = string.Empty;

        [Required]
        public string OwnerId { get; set; } = string.Empty;

        [Required]
        public string Status { get; set; } = string.Empty;
    }
}