namespace JobLyzerProject_Models.Options
{
    public class EmailSettings
    {
        public string SmtpServer { get; set; } = "://gmail.com";
        public int Port { get; set; } = 587;
        public string SenderName { get; set; } = "JobLyzer Portal";
        public string SenderEmail { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
        public string FrontendBaseUrl { get; set; } = "http://localhost:4200";
    }

    public class JwtSettings
    {
        public string Key { get; set; } = string.Empty;
        public string Issuer { get; set; } = "JobLyzerAPI";
        public string Audience { get; set; } = "JobLyzerUI";
        public int ExpiryHours { get; set; } = 8;
    }
}
