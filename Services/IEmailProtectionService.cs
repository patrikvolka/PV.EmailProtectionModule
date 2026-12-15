using PV.EmailProtectionModule.Models;

namespace PV.EmailProtectionModule.Services
{
    public interface IEmailProtectionService
    {
        /// <summary>
        /// Chrání všechny emailové adresy v HTML řetězci (explicitní volání – nezávisí na AutoDetectEmails,
        /// pouze na tom, zda je ochrana povolená).
        /// </summary>
        Task<string> ProtectEmailsInHtmlAsync(string html);

        /// <summary>
        /// Chrání všechny emailové adresy v HTML řetězci s danými nastaveními.
        /// Vrací původní instanci řetězce, pokud nedošlo ke změně.
        /// </summary>
        string ProtectEmailsInHtml(string html, EmailProtectionSettings settings);

        /// <summary>
        /// Zakóduje jednotlivý email
        /// </summary>
        string EncodeEmail(string email, int key);

        /// <summary>
        /// Zjistí, zda je ochrana emailů povolena
        /// </summary>
        Task<bool> IsEnabledAsync();

        /// <summary>
        /// Získá aktuální kódovací klíč
        /// </summary>
        Task<int> GetEncryptionKeyAsync();

        /// <summary>
        /// Získá nastavení ochrany emailů
        /// </summary>
        Task<EmailProtectionSettings> GetSettingsAsync();

        /// <summary>
        /// Vytvoří chráněný HTML element pro email (výstup je escapované HTML)
        /// </summary>
        Task<string> CreateProtectedEmailElementAsync(string email);

        /// <summary>
        /// Vytvoří chráněný HTML element pro email s režimem ochrany pro tuto adresu
        /// (null = režim z nastavení). Výstup je escapované HTML.
        /// </summary>
        Task<string> CreateProtectedEmailElementAsync(string email, EmailProtectionMode? mode);

        /// <summary>
        /// Vytvoří chráněný HTML element pro email s režimem ochrany a zobrazením ikony pro tuto adresu.
        /// Výstup je escapované HTML.
        /// </summary>
        /// <param name="email">E-mailová adresa (může obsahovat parametry, např. ?subject=…).</param>
        /// <param name="mode">Režim ochrany; null = režim z nastavení.</param>
        /// <param name="showIcon">Zobrazit ikonu obálky; null = podle nastavení.</param>
        /// <returns>HTML chráněného elementu, nebo prostý mailto odkaz při vypnuté ochraně.</returns>
        Task<string> CreateProtectedEmailElementAsync(string email, EmailProtectionMode? mode, bool? showIcon);
    }
}
