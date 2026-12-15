using PV.EmailProtectionModule.ViewModels;

namespace PV.EmailProtectionModule.Models
{
    /// <summary>
    /// Způsob ochrany viditelných e-mailových adres a mailto odkazů.
    /// </summary>
    public enum EmailProtectionMode
    {
        /// <summary>Adresa je ve stránce zakódovaná (XOR) a JavaScript ji dekóduje automaticky.</summary>
        Obfuscation = 0,

        /// <summary>Adresa ve stránce není; po kliknutí ji JavaScript vyžádá ze serveru (šifrovaný token, rate limit).</summary>
        RevealOnClick = 1,
    }

    public class EmailProtectionSettings
    {
        // Základní nastavení
        public bool EnableEmailProtection { get; set; } = true;
        public EmailProtectionMode ProtectionMode { get; set; } = EmailProtectionMode.Obfuscation;
        public int EncryptionKey { get; set; } = 156;
        public string ProtectedEmailClass { get; set; } = "email-protected";

        /// <summary>
        /// Náhradní text místo adresy v režimu obfuskace. Prázdná hodnota znamená lokalizovaný výchozí text
        /// (<see cref="Utilities.EmailProtectionUtility.DefaultFallbackText"/> v jazyce stránky).
        /// </summary>
        public string FallbackText { get; set; } = "";
        public bool AutoDetectEmails { get; set; } = false;
        public bool ShowEmailIcon { get; set; } = true;
        public string ExcludedSelectors { get; set; } = "";

        // Režim "Zobrazit po kliknutí"
        /// <summary>
        /// Text tlačítka v režimu „Zobrazit po kliknutí“. Prázdná hodnota znamená lokalizovaný výchozí text
        /// (<see cref="Utilities.EmailProtectionUtility.DefaultRevealText"/> v jazyce stránky).
        /// </summary>
        public string RevealText { get; set; } = "";
        public int RevealMaxRequests { get; set; } = 20;
        public int RevealWindowMinutes { get; set; } = 10;

        // Rozsah automatické ochrany
        public bool ProtectAttributes { get; set; } = true;
        public bool ProtectStructuredData { get; set; } = true;

        // Pokročilé nastavení
        public bool EnableDebugMode { get; set; } = false;
        public string CustomJavaScript { get; set; } = "";
        public string CustomCss { get; set; } = "";

        // Cache nastavení
        public bool EnableCaching { get; set; } = true;
        public int CacheExpirationMinutes { get; set; } = 60;

        // Logování
        public bool EnableLogging { get; set; } = false;
        public LogLevel LogLevel { get; set; } = LogLevel.Information;

        // Whitelist/Blacklist
        public string WhitelistDomains { get; set; } = "";
        public string BlacklistDomains { get; set; } = "";

        // Výkonnostní nastavení
        public int MaxEmailsPerPage { get; set; } = 50;
        public bool EnableAsyncProcessing { get; set; } = true;

        // Bezpečnostní nastavení
        public bool ValidateEmailFormat { get; set; } = true;
        public bool AllowExternalDomains { get; set; } = true;
        public int MaxEmailLength { get; set; } = 254;
    }
}
