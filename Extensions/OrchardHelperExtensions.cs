using Microsoft.AspNetCore.Html;
using Microsoft.Extensions.DependencyInjection;
using OrchardCore;
using OrchardCore.ResourceManagement;
using PV.EmailProtectionModule.Models;
using PV.EmailProtectionModule.Services;
using PV.EmailProtectionModule.Utilities;

namespace PV.EmailProtectionModule.Extensions
{
    /// <summary>
    /// Extension metody pro IOrchardHelper - dostupné v jakékoli šabloně po aktivaci modulu.
    /// Všechny vstupy (email, texty) se escapují.
    /// </summary>
    public static class OrchardHelperExtensions
    {
        /// <summary>
        /// Vytvoří chráněný email pomocí OrchardCore služeb (s nastavením z adminu)
        /// </summary>
        /// <param name="orchardHelper">OrchardHelper instance</param>
        /// <param name="email">Emailová adresa</param>
        /// <param name="displayText">Prostý text, který se zobrazí, když je ochrana vypnutá (volitelné)</param>
        /// <param name="mode">Režim ochrany pro tuto adresu; null = režim z nastavení</param>
        /// <param name="showIcon">Zobrazit ikonu obálky; null = podle nastavení (false, když má šablona vlastní ikonu)</param>
        /// <returns>Chráněný element, nebo prostý mailto odkaz, když je ochrana vypnutá nebo modul není zapnutý.</returns>
        public static async Task<IHtmlContent> ProtectedEmailAsync(this IOrchardHelper orchardHelper, string email, string? displayText = null, EmailProtectionMode? mode = null, bool? showIcon = null)
        {
            if (string.IsNullOrEmpty(email))
                return HtmlString.Empty;

            try
            {
                var emailProtectionService = orchardHelper.HttpContext.RequestServices.GetService<IEmailProtectionService>();

                if (emailProtectionService == null || !await emailProtectionService.IsEnabledAsync())
                {
                    return EmailProtectionUtility.CreatePlainMailtoLink(email, displayText);
                }

                // Výstup služby je sestaven přes TagBuilder, tj. již escapovaný
                return new HtmlString(await emailProtectionService.CreateProtectedEmailElementAsync(email, mode, showIcon));
            }
            catch
            {
                return EmailProtectionUtility.CreatePlainMailtoLink(email, displayText);
            }
        }

        /// <summary>
        /// Statická verze pro rychlé použití bez DI
        /// </summary>
        public static IHtmlContent ProtectedEmail(this IOrchardHelper orchardHelper, string email, string? displayText = null, int key = EmailProtectionUtility.DefaultKey)
        {
            if (string.IsNullOrEmpty(email))
                return HtmlString.Empty;

            return EmailProtectionUtility.CreateProtectedEmailHtml(email, EmailProtectionUtility.BaseCssClass, displayText, key);
        }

        /// <summary>
        /// Vytvoří chráněný emailový odkaz s vlastním textem (prostý text, escapuje se)
        /// </summary>
        public static IHtmlContent ProtectedEmailLink(this IOrchardHelper orchardHelper, string email, string? linkText = null, int key = EmailProtectionUtility.DefaultKey)
        {
            return EmailProtectionUtility.CreateProtectedEmailLink(email, linkText, EmailProtectionUtility.BaseCssClass, key);
        }

        /// <summary>
        /// Zajistí načtení JavaScript dekodéru (přes resource manager – kompatibilní s CSP, bez duplicit).
        /// Volejte v šabloně před vykreslením FootScript resources.
        /// </summary>
        public static IHtmlContent EmailProtectionScript(this IOrchardHelper orchardHelper)
        {
            orchardHelper.HttpContext.RequestServices.GetRequiredService<IResourceManager>()
                .RegisterResource("script", "EmailProtection").AtFoot();
            return HtmlString.Empty;
        }

        /// <summary>
        /// Zajistí načtení CSS stylů pro chráněné emaily (přes resource manager).
        /// </summary>
        public static IHtmlContent EmailProtectionStyles(this IOrchardHelper orchardHelper)
        {
            orchardHelper.HttpContext.RequestServices.GetRequiredService<IResourceManager>()
                .RegisterResource("stylesheet", "EmailProtection");
            return HtmlString.Empty;
        }

        /// <summary>
        /// Chrání všechny emaily v HTML obsahu
        /// </summary>
        /// <param name="orchardHelper">OrchardHelper instance</param>
        /// <param name="html">HTML obsah (považuje se za důvěryhodné HTML – vrací se jako HTML)</param>
        /// <param name="key">Nepoužívá se, klíč se bere z nastavení (ponecháno kvůli kompatibilitě)</param>
        public static async Task<IHtmlContent> ProtectEmailsInHtmlAsync(this IOrchardHelper orchardHelper, string html, int key = EmailProtectionUtility.DefaultKey)
        {
            if (string.IsNullOrEmpty(html))
                return HtmlString.Empty;

            try
            {
                var emailProtectionService = orchardHelper.HttpContext.RequestServices.GetService<IEmailProtectionService>();
                if (emailProtectionService != null)
                {
                    return new HtmlString(await emailProtectionService.ProtectEmailsInHtmlAsync(html));
                }
            }
            catch
            {
                // Fallback níže
            }

            return new HtmlString(html);
        }
    }
}
