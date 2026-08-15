namespace BEShoe.Settings
{
    public class EmailSettings
    {
        public const string SectionName = "Email";

        public string SmtpHost { get; set; } = "smtp.gmail.com";
        public int SmtpPort { get; set; } = 587;
        public string SenderName { get; set; } = "Shoe Store";
        public string SenderEmail { get; set; } = string.Empty;
        public string Username { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
        public bool UseSsl { get; set; }
        public string FrontendBaseUrl { get; set; } = "http://localhost:5173";
    }
}
