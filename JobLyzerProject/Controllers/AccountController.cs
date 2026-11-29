using JobLyzerProject_Models.DTOs;
using JobLyzerProject_Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System;
using System.IO;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;

namespace JobLyzerProject.Controllers
{
    [ApiController]
    [Route("api/auth")]
    public class AccountController : ControllerBase
    {
        private readonly IAuthService _authService;

        public AccountController(IAuthService authService)
        {
            _authService = authService;
        }

        [HttpPost("register")]
        public async Task<ActionResult<AuthResponseDto>> Register([FromBody] UnifiedRegisterRequestDto request)
        {
            var result = await _authService.RegisterAsync(request);
            if (!result.Success)
                return BadRequest(result);

            return Ok(result);
        }

        [HttpPost("login")]
        public async Task<ActionResult<AuthResponseDto>> Login([FromBody] LoginRequestDto request)
        {
            var result = await _authService.LoginAsync(request);
            if (!result.Success)
                return Unauthorized(result);

            return Ok(result);
        }

        [Authorize]
        [HttpGet("profile")]
        public async Task<ActionResult<UserProfileResponseDto>> GetProfile()
        {
            if (!Guid.TryParse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value, out Guid userId))
                return Unauthorized();

            var profile = await _authService.GetUserProfileAsync(userId);
            if (profile == null)
                return NotFound(new ApiResponseDto { Success = false, Message = "Profile not found." });

            return Ok(profile);
        }

        [Authorize]
        [HttpPut("profile")]
        public async Task<ActionResult<ApiResponseDto>> UpdateProfile([FromBody] UpdateProfileRequestDto request)
        {
            if (!Guid.TryParse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value, out Guid userId))
                return Unauthorized();

            var result = await _authService.UpdateProfileAsync(userId, request);
            if (!result.Success)
                return BadRequest(result);

            return Ok(result);
        }

        [Authorize]
        [HttpPost("profile-photo")]
        public async Task<ActionResult<ApiResponseDto>> UploadProfilePhoto(IFormFile photo)
        {
            if (!Guid.TryParse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value, out Guid userId))
                return Unauthorized();

            if (photo == null || photo.Length == 0)
                return BadRequest(new ApiResponseDto { Success = false, Message = "No photo file provided." });

            var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".webp" };
            var ext = Path.GetExtension(photo.FileName).ToLowerInvariant();
            if (!allowedExtensions.Contains(ext))
                return BadRequest(new ApiResponseDto { Success = false, Message = "Only JPG, PNG, and WEBP images are allowed." });

            var folderPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "profile-photos");
            Directory.CreateDirectory(folderPath);

            foreach (var existing in Directory.GetFiles(folderPath, $"{userId}.*"))
                System.IO.File.Delete(existing);

            var fileName = $"{userId}{ext}";
            var fullPath = Path.Combine(folderPath, fileName);

            using (var stream = new FileStream(fullPath, FileMode.Create))
            {
                await photo.CopyToAsync(stream);
            }

            var photoUrl = $"/profile-photos/{fileName}";
            var result = await _authService.UpdateProfilePhotoAsync(userId, photoUrl);

            return Ok(new ApiResponseDto { Success = true, Message = photoUrl });
        }

        [Authorize]
        [HttpPost("change-password")]
        public async Task<ActionResult<ApiResponseDto>> ChangePassword([FromBody] ChangePasswordRequestDto request)
        {
            if (!Guid.TryParse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value, out Guid userId))
                return Unauthorized();

            var result = await _authService.ChangePasswordAsync(userId, request);
            if (!result.Success)
                return BadRequest(result);

            return Ok(result);
        }

        [HttpPost("forgot-password")]
        public async Task<ActionResult<ApiResponseDto>> ForgotPassword([FromBody] ForgotPasswordRequestDto request)
        {
            var result = await _authService.ForgotPasswordAsync(request);
            return Ok(result);
        }

        [HttpPost("reset-password")]
        public async Task<ActionResult<ApiResponseDto>> ResetPassword([FromBody] ResetPasswordRequestDto request)
        {
            var result = await _authService.ResetPasswordAsync(request);
            if (!result.Success)
                return BadRequest(result);

            return Ok(result);
        }

        [Authorize(Roles = "Admin")]
        [HttpGet("admin-check")]
        public ActionResult<ApiResponseDto> AdminOnlyCheck()
            => Ok(new ApiResponseDto { Success = true, Message = "Authorized as Admin." });

        [Authorize(Roles = "Recruiter")]
        [HttpGet("recruiter-check")]
        public ActionResult<ApiResponseDto> RecruiterOnlyCheck()
            => Ok(new ApiResponseDto { Success = true, Message = "Authorized as Recruiter." });

        [Authorize(Roles = "Student")]
        [HttpGet("student-check")]
        public ActionResult<ApiResponseDto> StudentOnlyCheck()
            => Ok(new ApiResponseDto { Success = true, Message = "Authorized as Student." });
    }
}
