using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.Globalization;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.RegularExpressions;
using System.Text.Unicode;

namespace PV.EmailProtectionModule.Utilities
{
    /// <summary>
    /// Statické utility metody pro ochranu emailů - použitelné v jakékoli šabloně.
    /// Veškeré HTML se skládá přes <see cref="TagBuilder"/>, takže vstupy jsou vždy escapované.
    /// </summary>
    public static class EmailProtectionUtility
    {
        /// <summary>Třída, podle které klientský skript hledá chráněné emaily. Přidává se vždy.</summary>
        public const string BaseCssClass = "email-protected";

        /// <summary>Výchozí kódovací klíč (1–255).</summary>
        public const int DefaultKey = 156;

        /// <summary>
        /// Výchozí náhradní text (anglický originál). Služba ho při prázdném nastavení překládá přes lokalizaci;
        /// statické metody bez DI ho používají tak, jak je.
        /// </summary>
        public const string DefaultFallbackText = "[Email protected from spam bots]";

        /// <summary>
        /// Výchozí text tlačítka pro režim „Zobrazit po kliknutí“ (anglický originál). Služba ho při prázdném
        /// nastavení překládá přes lokalizaci.
        /// </summary>
        public const string DefaultRevealText = "Show email";

        /// <summary>Text, kterým se nahradí adresa v atributech, metadatech a strukturovaných datech.</summary>
        public const string AttributePlaceholder = "[e-mail]";

        /// <summary>Atribut, kterým lze ochranu vypnout pro element a jeho potomky.</summary>
        public const string ExclusionAttribute = "data-no-email-protection";

        /// <summary>Povolený tvar CSS třídy (jedna třída, bez mezer a speciálních znaků).</summary>
        public const string CssClassPattern = @"^-?[A-Za-z_][A-Za-z0-9_-]{0,99}$";

        private static readonly Regex CssClassRegex = new(CssClassPattern, RegexOptions.CultureInvariant);

        private static readonly HtmlEncoder Encoder = HtmlEncoder.Create(UnicodeRanges.All);

        public static bool IsValidKey(int key) => key is >= 1 and <= 255;

        /// <summary>Vrátí klíč v rozsahu 1–255; neplatnou hodnotu nahradí výchozím klíčem.</summary>
        public static int NormalizeKey(int key) => IsValidKey(key) ? key : DefaultKey;

        public static bool IsValidCssClass(string? cssClass)
            => !string.IsNullOrEmpty(cssClass) && CssClassRegex.IsMatch(cssClass);

        /// <summary>Vrátí platnou CSS třídu; neplatnou hodnotu nahradí <see cref="BaseCssClass"/>.</summary>
        public static string NormalizeCssClass(string? cssClass)
            => IsValidCssClass(cssClass) ? cssClass! : BaseCssClass;

        /// <summary>
        /// Zakóduje email pomocí XOR (obfuskace, nikoli šifrování – klíč je součástí výstupu).
        /// Formát: 2 hex znaky klíče + 2 hex znaky za každý bajt UTF-8 reprezentace.
        /// Pro ASCII adresy je výstup shodný s původním formátem modulu.
        /// </summary>
        /// <param name="email">Emailová adresa (případně včetně ?subject=…)</param>
        /// <param name="key">Klíč 1–255; neplatná hodnota se nahradí výchozí</param>
        public static string EncodeEmail(string email, int key = DefaultKey)
        {
            if (string.IsNullOrEmpty(email))
                return string.Empty;

            key = NormalizeKey(key);
            var bytes = Encoding.UTF8.GetBytes(email);
            var result = new StringBuilder((bytes.Length + 1) * 2);

            result.Append(key.ToString("x2", CultureInfo.InvariantCulture));
            foreach (var b in bytes)
            {
                result.Append((b ^ key).ToString("x2", CultureInfo.InvariantCulture));
            }

            return result.ToString();
        }

        /// <summary>
        /// Sestaví element s chráněným emailem. Obsah (<paramref name="content"/>) musí být již bezpečné HTML.
        /// </summary>
        public static TagBuilder CreateProtectedElement(string email, string? cssClass, IHtmlContent content, int key, string tagName = "span", bool keepContent = false)
        {
            var tag = new TagBuilder(tagName);
            tag.AddCssClass(BaseCssClass);

            var customClass = NormalizeCssClass(cssClass);
            if (!string.Equals(customClass, BaseCssClass, StringComparison.Ordinal))
            {
                tag.AddCssClass(customClass);
            }

            tag.Attributes["data-encoded"] = EncodeEmail(email, key);
            if (keepContent)
            {
                tag.Attributes["data-keep-content"] = "1";
            }

            tag.InnerHtml.AppendHtml(content);
            return tag;
        }

        /// <summary>
        /// Sestaví element pro režim "Zobrazit po kliknutí": adresa ve stránce není, je jen šifrovaný token
        /// a URL endpointu, ze kterého ji klientský skript po kliknutí vyžádá.
        /// </summary>
        public static TagBuilder CreateRevealElement(string token, string revealUrl, string? cssClass, IHtmlContent content, bool keepContent = false)
        {
            var tag = new TagBuilder("span");
            tag.AddCssClass(BaseCssClass);

            var customClass = NormalizeCssClass(cssClass);
            if (!string.Equals(customClass, BaseCssClass, StringComparison.Ordinal))
            {
                tag.AddCssClass(customClass);
            }

            tag.Attributes["role"] = "button";
            tag.Attributes["tabindex"] = "0";
            tag.Attributes["data-email-token"] = token;
            tag.Attributes["data-reveal-url"] = revealUrl;
            if (keepContent)
            {
                tag.Attributes["data-keep-content"] = "1";
            }

            tag.InnerHtml.AppendHtml(content);
            return tag;
        }

        /// <summary>
        /// Běžný (nechráněný) mailto odkaz – escapovaný. Používá se, když je ochrana vypnutá.
        /// </summary>
        public static IHtmlContent CreatePlainMailtoLink(string email, string? displayText = null)
        {
            if (string.IsNullOrEmpty(email))
                return HtmlString.Empty;

            var tag = new TagBuilder("a");
            tag.Attributes["href"] = "mailto:" + email;
            tag.InnerHtml.Append(displayText ?? email);
            return tag;
        }

        /// <summary>
        /// Vytvoří kompletní HTML pro chráněný email
        /// </summary>
        /// <param name="email">Emailová adresa</param>
        /// <param name="cssClass">Další CSS třída (třída email-protected se přidává vždy)</param>
        /// <param name="fallbackText">Prostý text zobrazený, když je JS vypnutý (escapuje se)</param>
        /// <param name="key">Klíč 1–255</param>
        public static IHtmlContent CreateProtectedEmailHtml(string email, string cssClass = BaseCssClass, string? fallbackText = null, int key = DefaultKey)
        {
            if (string.IsNullOrEmpty(email))
                return HtmlString.Empty;

            var content = new HtmlContentBuilder().Append(fallbackText ?? DefaultFallbackText);
            return CreateProtectedElement(email, cssClass, content, key);
        }

        /// <summary>
        /// Vytvoří chráněný emailový odkaz s vlastním textem
        /// </summary>
        /// <param name="email">Emailová adresa</param>
        /// <param name="displayText">Prostý text odkazu (escapuje se). Pokud není zadán, zobrazí se po dekódování adresa.</param>
        /// <param name="cssClass">Další CSS třída</param>
        /// <param name="key">Klíč 1–255</param>
        public static IHtmlContent CreateProtectedEmailLink(string email, string? displayText = null, string cssClass = BaseCssClass, int key = DefaultKey)
        {
            if (string.IsNullOrEmpty(email))
                return HtmlString.Empty;

            // Dříve se při chybějícím textu vypsal samotný email v čitelné podobě – tím se ochrana obcházela.
            var keepContent = !string.IsNullOrWhiteSpace(displayText);
            var content = new HtmlContentBuilder().Append(keepContent ? displayText : DefaultFallbackText);
            return CreateProtectedElement(email, cssClass, content, key, keepContent: keepContent);
        }

        /// <summary>Vyrenderuje <see cref="IHtmlContent"/> do řetězce.</summary>
        public static string ToHtmlString(IHtmlContent content)
        {
            using var writer = new StringWriter();
            content.WriteTo(writer, Encoder);
            return writer.ToString();
        }

        /// <summary>
        /// Generuje inline JavaScript pro dekódování emailů.
        /// </summary>
        [Obsolete("Inline skript nelze použít s přísnou CSP. Použijte resource 'EmailProtection' (IResourceManager) nebo Orchard.EmailProtectionScript().")]
        public static IHtmlContent GetDecodeScript()
        {
            const string script = @"
<script type=""text/javascript"">
(function() {
    'use strict';
    if (window.EmailProtection || window.EmailProtectionDecoder) return;

    function decodeEmail(s) {
        if (typeof s !== 'string' || s.length < 4 || s.length % 2 !== 0 || !/^[0-9a-f]+$/i.test(s)) return '';
        var key = parseInt(s.substr(0, 2), 16);
        var bytes = new Uint8Array(s.length / 2 - 1);
        for (var i = 2, j = 0; i < s.length; i += 2, j++) bytes[j] = parseInt(s.substr(i, 2), 16) ^ key;
        try {
            var r = new TextDecoder('utf-8', { fatal: true }).decode(bytes);
            return /[\u0000-\u001f\u007f]/.test(r) ? '' : r;
        } catch (e) { return ''; }
    }

    function updateProtectedEmails() {
        document.querySelectorAll('.email-protected[data-encoded]').forEach(function(el) {
            var decoded = decodeEmail(el.getAttribute('data-encoded'));
            if (!decoded || !el.parentNode) return;
            var address = decoded.split('?')[0];
            if (el.parentElement && el.parentElement.closest('a')) {
                el.parentNode.replaceChild(document.createTextNode(address), el);
                return;
            }
            var link = document.createElement('a');
            link.href = 'mailto:' + decoded;
            if (el.hasAttribute('data-keep-content')) {
                while (el.firstChild) link.appendChild(el.firstChild);
            } else {
                link.textContent = address;
            }
            link.title = 'Poslat email na: ' + address;
            var cls = el.getAttribute('data-original-class') ||
                Array.prototype.filter.call(el.classList, function(c) { return c !== 'email-protected'; }).join(' ');
            if (cls) link.className = cls;
            el.parentNode.replaceChild(link, el);
        });
    }

    if (document.readyState === 'loading') {
        document.addEventListener('DOMContentLoaded', updateProtectedEmails);
    } else {
        updateProtectedEmails();
    }

    window.EmailProtectionDecoder = { decode: decodeEmail, updateAll: updateProtectedEmails, version: '2.0.0' };
})();
</script>";

            return new HtmlString(script);
        }

        /// <summary>
        /// Generuje CSS styly pro chráněné emaily
        /// </summary>
        [Obsolete("Inline styly nelze použít s přísnou CSP. Použijte resource 'EmailProtection' (IResourceManager) nebo Orchard.EmailProtectionStyles().")]
        public static IHtmlContent GetProtectionStyles()
        {
            const string styles = @"
<style type=""text/css"">
.email-protected {
    cursor: default;
    font-style: italic;
    opacity: 0.8;
}

.email-protected:before {
    content: '\2709\FE0E ';
    opacity: 0.7;
}

.email-protected:focus {
    outline: 2px solid #0066cc;
    outline-offset: 2px;
}

@media (prefers-color-scheme: dark) {
    .email-protected {
        opacity: 0.9;
    }
}

@media print {
    .email-protected:before {
        content: 'Email: ';
    }
    .email-protected:after {
        content: ' [chráněno]';
        font-size: 0.8em;
    }
}
</style>";

            return new HtmlString(styles);
        }
    }
}
