using System.ComponentModel.DataAnnotations;

namespace TechnicalTest.Application.DTOs
{
    public class AuthRequest
    {
        [Required]
        public string Username { get; set; } = string.Empty;

        [Required]
        public string Password { get; set; } = string.Empty;
    }
}