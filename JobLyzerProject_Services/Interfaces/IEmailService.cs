using JobLyzerProject_Models.DTOs;
using System.Threading.Tasks;

namespace JobLyzerProject_Services.Interfaces
{
    public interface IEmailService
    {
        Task<bool> SendEmailAsync(EmailRequestDto request);
    }
}
