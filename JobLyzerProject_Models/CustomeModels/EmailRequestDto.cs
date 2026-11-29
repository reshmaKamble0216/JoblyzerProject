using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace JobLyzerProject_Models.DTOs
{
    public class EmailRequestDto
    {
        [Required, EmailAddress]
        public string ToEmail { get; set; } = null!;

        public string? ReceiverName { get; set; }

        [Required]
        public string Subject { get; set; } = null!;

        [Required]
        public string HtmlBody { get; set; } = null!;

        public List<string>? CcEmails { get; set; }
    }
}
