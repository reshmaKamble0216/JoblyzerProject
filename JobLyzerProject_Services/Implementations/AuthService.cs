using JobLyzerProject_Models.DTOs;
using JobLyzerProject_Models.Models;
using JobLyzerProject_Models.Options;
using JobLyzerProject_Services.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using System;
using System.Collections.Concurrent;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Threading.Tasks;

namespace JoblyzerProject_Services.Implementations
{
    public class AuthService : IAuthService
    {
        private readonly JobPlatformContext _context;
        private readonly IEmailService _emailService;
        private readonly IJwtTokenService _jwtTokenService;
        private readonly EmailSettings _emailSettings;

        private static readonly ConcurrentDictionary<string, (string Token, DateTime ExpiresAt)> _resetTokens = new();

        public AuthService(
            JobPlatformContext context,
            IEmailService emailService,
            IJwtTokenService jwtTokenService,
            IOptions<EmailSettings> emailSettings)
        {
            _context = context;
            _emailService = emailService;
            _jwtTokenService = jwtTokenService;
            _emailSettings = emailSettings.Value;
        }

        public async Task SeedDefaultRolesAsync()
        {
            string[] defaultRoles = { "Admin", "Recruiter", "Student" };
            foreach (var roleName in defaultRoles)
            {
                if (!await _context.Roles.AnyAsync(r => r.Name == roleName))
                {
                    _context.Roles.Add(new Role
                    {
                        Id = Guid.NewGuid(),
                        Name = roleName
                    });
                }
            }
            await _context.SaveChangesAsync();
        }

        public async Task<AuthResponseDto> RegisterAsync(UnifiedRegisterRequestDto request)
        {
            await SeedDefaultRolesAsync();

            var normalizedRole = (request.Role ?? "Student").Trim().ToLowerInvariant();
            var role = await _context.Roles.FirstOrDefaultAsync(r => r.Name.ToLower() == normalizedRole);

            if (role == null)
            {
                return new AuthResponseDto
                {
                    Success = false,
                    Message = "Invalid role. Allowed roles: Student, Recruiter, Admin."
                };
            }

            if (role.Name == "Recruiter" && string.IsNullOrWhiteSpace(request.CompanyName))
            {
                return new AuthResponseDto
                {
                    Success = false,
                    Message = "CompanyName is required for Recruiter registration."
                };
            }

            var normalizedEmail = request.Email.Trim().ToLowerInvariant();
            if (await _context.Users.AnyAsync(u => u.Email.ToLower() == normalizedEmail))
            {
                return new AuthResponseDto
                {
                    Success = false,
                    Message = "Email is already registered."
                };
            }

            var user = new User
            {
                Id = Guid.NewGuid(),
                FullName = request.FullName.Trim(),
                Email = request.Email.Trim(),
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password),
                RoleId = role.Id,
                CreatedAt = DateTime.UtcNow
            };

            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            if (role.Name == "Student")
            {
                _context.StudentProfiles.Add(new StudentProfile
                {
                    UserId = user.Id,
                    Headline = request.Headline,
                    GraduationYear = request.GraduationYear,
                    ResumeUrl = request.ResumeUrl
                });
                await _context.SaveChangesAsync();
            }
            else if (role.Name == "Recruiter")
            {
                _context.RecruiterProfiles.Add(new RecruiterProfile
                {
                    UserId = user.Id,
                    CompanyName = request.CompanyName!.Trim(),
                    CompanyWebsite = request.CompanyWebsite
                });
                await _context.SaveChangesAsync();
            }

            await _emailService.SendEmailAsync(new EmailRequestDto
            {
                ToEmail = user.Email,
                ReceiverName = user.FullName,
                Subject = $"Welcome to JobLyzer, {user.FullName}!",
                HtmlBody = $@"
                    <h2>Welcome to JobLyzer Portal!</h2>
                    <p>Hi <strong>{user.FullName}</strong>,</p>
                    <p>Your registration as a <strong>{role.Name}</strong> was successful.</p>
                    <p>Best Regards,<br/><strong>JobLyzer Team</strong></p>"
            });

            var profile = await GetUserProfileAsync(user.Id);
            var token = _jwtTokenService.GenerateToken(user, role.Name);

            return new AuthResponseDto
            {
                Success = true,
                Message = $"{role.Name} registered successfully.",
                Token = token,
                User = profile
            };
        }

        public async Task<AuthResponseDto> LoginAsync(LoginRequestDto request)
        {
            var normalizedEmail = request.Email.Trim().ToLowerInvariant();
            var user = await _context.Users
                .Include(u => u.Role)
                .FirstOrDefaultAsync(u => u.Email.ToLower() == normalizedEmail);

            if (user == null || !VerifyPassword(request.Password, user.PasswordHash))
            {
                return new AuthResponseDto
                {
                    Success = false,
                    Message = "Invalid email or password."
                };
            }

            var roleName = user.Role?.Name ?? "Student";
            var profile = await GetUserProfileAsync(user.Id);
            var token = _jwtTokenService.GenerateToken(user, roleName);

            return new AuthResponseDto
            {
                Success = true,
                Message = "Login successful.",
                Token = token,
                User = profile
            };
        }

        public async Task<UserProfileResponseDto?> GetUserProfileAsync(Guid userId)
        {
            var user = await _context.Users
                .Include(u => u.Role)
                .Include(u => u.StudentProfile)
                .Include(u => u.RecruiterProfile)
                .FirstOrDefaultAsync(u => u.Id == userId);

            if (user == null) return null;

            var photoDir = Path.Combine("wwwroot", "profile-photos");
            var photoFile = Directory.Exists(photoDir)
                ? Directory.GetFiles(photoDir, $"{userId}.*").FirstOrDefault()
                : null;

            return new UserProfileResponseDto
            {
                UserId = user.Id,
                FullName = user.FullName,
                Email = user.Email,
                Role = user.Role?.Name ?? "Student",
                ProfilePhotoUrl = photoFile != null ? $"/profile-photos/{Path.GetFileName(photoFile)}" : null,
                CreatedAt = user.CreatedAt,
                Headline = user.StudentProfile?.Headline,
                GraduationYear = user.StudentProfile?.GraduationYear,
                ResumeUrl = user.StudentProfile?.ResumeUrl,
                CompanyName = user.RecruiterProfile?.CompanyName,
                CompanyWebsite = user.RecruiterProfile?.CompanyWebsite
            };
        }

        public async Task<ApiResponseDto> UpdateProfileAsync(Guid userId, UpdateProfileRequestDto request)
        {
            var user = await _context.Users
                .Include(u => u.Role)
                .Include(u => u.StudentProfile)
                .Include(u => u.RecruiterProfile)
                .FirstOrDefaultAsync(u => u.Id == userId);

            if (user == null)
                return new ApiResponseDto { Success = false, Message = "User not found." };

            user.FullName = request.FullName.Trim();

            if (user.Role?.Name == "Student" && user.StudentProfile != null)
            {
                user.StudentProfile.Headline = request.Headline;
                user.StudentProfile.GraduationYear = request.GraduationYear;
            }
            else if (user.Role?.Name == "Recruiter" && user.RecruiterProfile != null)
            {
                if (!string.IsNullOrWhiteSpace(request.CompanyName))
                    user.RecruiterProfile.CompanyName = request.CompanyName.Trim();
                user.RecruiterProfile.CompanyWebsite = request.CompanyWebsite;
            }

            await _context.SaveChangesAsync();
            return new ApiResponseDto { Success = true, Message = "Profile updated successfully." };
        }

        public async Task<ApiResponseDto> UpdateProfilePhotoAsync(Guid userId, string photoRelativeUrl)
        {
            var exists = await _context.Users.AnyAsync(u => u.Id == userId);
            if (!exists)
                return new ApiResponseDto { Success = false, Message = "User not found." };

            return new ApiResponseDto { Success = true, Message = photoRelativeUrl };
        }

        public async Task<ApiResponseDto> ResetPasswordAsync(ResetPasswordRequestDto request)
        {
            var normalizedEmail = request.Email.Trim().ToLowerInvariant();
            if (!_resetTokens.TryGetValue(normalizedEmail, out var entry) || entry.ExpiresAt < DateTime.UtcNow)
            {
                return new ApiResponseDto { Success = false, Message = "Reset link is invalid or has expired." };
            }

            if (!string.Equals(entry.Token, request.Token.Trim(), StringComparison.OrdinalIgnoreCase))
            {
                return new ApiResponseDto { Success = false, Message = "Invalid reset token." };
            }

            var user = await _context.Users.FirstOrDefaultAsync(u => u.Email.ToLower() == normalizedEmail);
            if (user == null)
                return new ApiResponseDto { Success = false, Message = "User not found." };

            user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.NewPassword);
            await _context.SaveChangesAsync();

            _resetTokens.TryRemove(normalizedEmail, out _);

            return new ApiResponseDto { Success = true, Message = "Password has been reset successfully." };
        }

        private static bool VerifyPassword(string plainPassword, string storedHash)
        {
            return storedHash.StartsWith("$2")
                ? BCrypt.Net.BCrypt.Verify(plainPassword, storedHash)
                : storedHash == plainPassword;
        }


        public async Task<ApiResponseDto> ChangePasswordAsync(Guid userId, ChangePasswordRequestDto request)
        {
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == userId);
            if (user == null)
                return new ApiResponseDto { Success = false, Message = "User not found." };

            if (!VerifyPassword(request.CurrentPassword, user.PasswordHash))
                return new ApiResponseDto { Success = false, Message = "Current password is incorrect." };

            user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.NewPassword);
            await _context.SaveChangesAsync();

            return new ApiResponseDto { Success = true, Message = "Password changed successfully." };
        }

        public async Task<ApiResponseDto> ForgotPasswordAsync(ForgotPasswordRequestDto request)
        {
            var normalizedEmail = request.Email.Trim().ToLowerInvariant();
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Email.ToLower() == normalizedEmail);

            if (user == null)
            {
                return new ApiResponseDto
                {
                    Success = true,
                    Message = "If an account exists with this email, a password reset link has been sent."
                };
            }

            var secureToken = Convert.ToHexString(RandomNumberGenerator.GetBytes(24));
            _resetTokens[normalizedEmail] = (secureToken, DateTime.UtcNow.AddMinutes(30));

            var resetLink = $"{_emailSettings.FrontendBaseUrl.TrimEnd('/')}/auth/reset-password?email={Uri.EscapeDataString(user.Email)}&token={secureToken}";

            await _emailService.SendEmailAsync(new EmailRequestDto
            {
                ToEmail = user.Email,
                ReceiverName = user.FullName,
                Subject = "Reset Your JobLyzer Password",
                HtmlBody = $@"
                    <h2>Password Reset Request</h2>
                    <p>Hi <strong>{user.FullName}</strong>,</p>
                    <p>Click the button below to reset your JobLyzer password (valid for 30 minutes):</p>
                    <p style='margin:20px 0;'>
                      <a href='{resetLink}' style='background:#2563eb;color:#fff;padding:12px 22px;text-decoration:none;border-radius:6px;font-weight:bold;'>
                        Reset Password
                      </a>
                    </p>
                    <p>Or copy this link into your browser:<br/>{resetLink}</p>"
            });

            return new ApiResponseDto
            {
                Success = true,
                Message = "Password reset link has been sent to your registered email."
            };
        }

    }
}
