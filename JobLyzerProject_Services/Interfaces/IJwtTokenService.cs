using JobLyzerProject_Models.Models;

namespace JobLyzerProject_Services.Interfaces
{
    public interface IJwtTokenService
    {
        string GenerateToken(User user, string roleName);
    }
}
