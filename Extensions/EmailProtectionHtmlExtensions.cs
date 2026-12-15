using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Mvc.Rendering;
using PV.EmailProtectionModule.Utilities;

namespace PV.EmailProtectionModule.Extensions
{
    public static class EmailProtectionHtmlExtensions
    {
        /// <summary>
        /// Vytvoří chráněný emailový odkaz. <paramref name="displayText"/> je prostý text (escapuje se).
        /// </summary>
        public static IHtmlContent ProtectedEmail(this IHtmlHelper htmlHelper, string email, string? displayText = null, int key = EmailProtectionUtility.DefaultKey)
        {
            if (string.IsNullOrEmpty(email))
                return HtmlString.Empty;

            return EmailProtectionUtility.CreateProtectedEmailHtml(email, EmailProtectionUtility.BaseCssClass, displayText, key);
        }
    }
}
