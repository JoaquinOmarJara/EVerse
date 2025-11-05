using TechnicalTest.Application.DTOs;

namespace TechnicalTest.Application.Interfaces
{
    public interface IAuthService
    {
        AuthResponse? GenerateJwtToken(AuthRequest request);
    }
}