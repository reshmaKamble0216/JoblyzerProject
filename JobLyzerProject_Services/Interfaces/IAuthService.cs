using JobLyzerProject_Models.DTOs;
using System;
using System.Threading.Tasks;

namespace JobLyzerProject_Services.Interfaces
{
    public interface IAuthService
    {
        Task SeedDefaultRolesAsync();
        Task<AuthResponseDto> RegisterAsync(UnifiedRegisterRequestDto request);
        Task<AuthResponseDto> LoginAsync(LoginRequestDto request);
        Task<UserProfileResponseDto?> GetUserProfileAsync(Guid userId);
        Task<ApiResponseDto> UpdateProfileAsync(Guid userId, UpdateProfileRequestDto request);
        Task<ApiResponseDto> UpdateProfilePhotoAsync(Guid userId, string photoRelativeUrl);
        Task<ApiResponseDto> ChangePasswordAsync(Guid userId, ChangePasswordRequestDto request);
        Task<ApiResponseDto> ForgotPasswordAsync(ForgotPasswordRequestDto request);
        Task<ApiResponseDto> ResetPasswordAsync(ResetPasswordRequestDto request);
    }
}
