using PV.EmailProtectionModule.Models;
using PV.EmailProtectionModule.Utilities;
using System.ComponentModel.DataAnnotations;

namespace PV.EmailProtectionModule.ViewModels
{
    public class EmailProtectionSettingsViewModel
    {
        [Display(Name = "Enable Email Protection")]
        public bool EnableEmailProtection { get; set; } = true;

        [Display(Name = "Protection mode")]
        public EmailProtectionMode ProtectionMode { get; set; } = EmailProtectionMode.Obfuscation;

        [Display(Name = "Reveal button text")]
        [StringLength(100, ErrorMessage = "Reveal button text can have a maximum of 100 characters")]
        public string? RevealText { get; set; } = "";

        [Display(Name = "Maximum reveals per IP address")]
        [Range(1, 1000, ErrorMessage = "Maximum reveals per IP address must be between 1 and 1000")]
        public int RevealMaxRequests { get; set; } = 20;

        [Display(Name = "Rate limit window (minutes)")]
        [Range(1, 1440, ErrorMessage = "Rate limit window must be between 1 and 1440 minutes")]
        public int RevealWindowMinutes { get; set; } = 10;

        [Display(Name = "Protect emails in attributes")]
        public bool ProtectAttributes { get; set; } = true;

        [Display(Name = "Remove emails from structured data (JSON-LD)")]
        public bool ProtectStructuredData { get; set; } = true;

        [Display(Name = "Encoding Key")]
        [Range(1, 255, ErrorMessage = "Encoding Key must be between 1 and 255")]
        public int EncryptionKey { get; set; } = 156;

        [Display(Name = "CSS class for protected emails")]
        [Required(ErrorMessage = "CSS class for protected emails is required")]
        [StringLength(100, ErrorMessage = "CSS class for protected emails can have a maximum of 100 characters")]
        [RegularExpression(EmailProtectionUtility.CssClassPattern, ErrorMessage = "Invalid CSS class. Use only letters, numbers, hyphens and underscores.")]
        public string ProtectedEmailClass { get; set; } = "email-protected";

        /// <summary>
        /// Prostý text – při výstupu se vždy escapuje, HTML není podporováno. Prázdná hodnota = lokalizovaný výchozí text.
        /// </summary>
        [Display(Name = "Alternative text")]
        [StringLength(200, ErrorMessage = "Alternative text can have a maximum of 200 characters")]
        public string? FallbackText { get; set; } = "";

        [Display(Name = "Automatically detect emails in content")]
        public bool AutoDetectEmails { get; set; } = false;

        [Display(Name = "Show email icon")]
        public bool ShowEmailIcon { get; set; } = true;

        [Display(Name = "Excluded CSS selectors")]
        [StringLength(500, ErrorMessage = "Excluded selectors can have a maximum of 500 characters")]
        public string? ExcludedSelectors { get; set; } = "";

        [Display(Name = "Enable debug mode")]
        public bool EnableDebugMode { get; set; } = false;

        [Display(Name = "Custom JavaScript")]
        [StringLength(2000, ErrorMessage = "Custom JavaScript can have a maximum of 2000 characters")]
        public string? CustomJavaScript { get; set; } = "";

        [Display(Name = "Custom CSS")]
        [StringLength(2000, ErrorMessage = "Custom CSS can have a maximum of 2000 characters")]
        public string? CustomCss { get; set; } = "";

        [Display(Name = "Enable caching")]
        public bool EnableCaching { get; set; } = true;

        [Display(Name = "Cache expiration time (minutes)")]
        [Range(1, 1440, ErrorMessage = "Cache expiration time must be between 1 and 1440 minutes")]
        public int CacheExpirationMinutes { get; set; } = 60;

        [Display(Name = "Enable logging")]
        public bool EnableLogging { get; set; } = false;

        [Display(Name = "Logging level")]
        public LogLevel LogLevel { get; set; } = LogLevel.Information;

        [Display(Name = "Whitelist domains")]
        [StringLength(1000, ErrorMessage = "Whitelist domains can have a maximum of 1000 characters")]
        public string? WhitelistDomains { get; set; } = "";

        [Display(Name = "Blacklist domains")]
        [StringLength(1000, ErrorMessage = "Blacklist domains can have a maximum of 1000 characters")]
        public string? BlacklistDomains { get; set; } = "";
    }

    public enum LogLevel
    {
        None = 0,
        Error = 1,
        Warning = 2,
        Information = 3,
        Debug = 4
    }
}
