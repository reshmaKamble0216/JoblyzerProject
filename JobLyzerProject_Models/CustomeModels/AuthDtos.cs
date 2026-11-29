using System;
using System.ComponentModel.DataAnnotations;

namespace JobLyzerProject_Models.DTOs
{
    public class LoginRequestDto
    {
        [Required, EmailAddress]
        public string Email { get; set; } = null!;

        [Required]
        public string Password { get; set; } = null!;
    }

    public class UnifiedRegisterRequestDto
    {
        [Required, MinLength(3)]
        public string FullName { get; set; } = null!;

        [Required, EmailAddress]
        public string Email { get; set; } = null!;

        [Required, MinLength(6)]
        public string Password { get; set; } = null!;

        [Required]
        public string Role { get; set; } = "Student";

        public string? Headline { get; set; }
        public int? GraduationYear { get; set; }
        public string? ResumeUrl { get; set; }

        public string? CompanyName { get; set; }
        public string? CompanyWebsite { get; set; }
    }

    public class ForgotPasswordRequestDto
    {
        [Required, EmailAddress]
        public string Email { get; set; } = null!;
    }

    public class ResetPasswordRequestDto
    {
        [Required, EmailAddress]
        public string Email { get; set; } = null!;

        [Required]
        public string Token { get; set; } = null!;

        [Required, MinLength(6)]
        public string NewPassword { get; set; } = null!;
    }

    public class ChangePasswordRequestDto
    {
        [Required]
        public string CurrentPassword { get; set; } = null!;

        [Required, MinLength(6)]
        public string NewPassword { get; set; } = null!;
    }

    public class UpdateProfileRequestDto
    {
        [Required, MinLength(3)]
        public string FullName { get; set; } = null!;

        public string? Headline { get; set; }
        public int? GraduationYear { get; set; }

        public string? CompanyName { get; set; }
        public string? CompanyWebsite { get; set; }
    }

    public class ApiResponseDto
    {
        public bool Success { get; set; }
        public string Message { get; set; } = null!;
    }

    public class AuthResponseDto
    {
        public bool Success { get; set; }
        public string Message { get; set; } = null!;
        public string? Token { get; set; }
        public UserProfileResponseDto? User { get; set; }
    }

    public class UserProfileResponseDto
    {
        public Guid UserId { get; set; }
        public string FullName { get; set; } = null!;
        public string Email { get; set; } = null!;
        public string Role { get; set; } = null!;
        public string? ProfilePhotoUrl { get; set; }
        public DateTime CreatedAt { get; set; }

        public string? Headline { get; set; }
        public int? GraduationYear { get; set; }
        public string? ResumeUrl { get; set; }
        public string? CompanyName { get; set; }
        public string? CompanyWebsite { get; set; }
    }
}
