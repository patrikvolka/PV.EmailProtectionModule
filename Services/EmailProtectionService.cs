using HtmlAgilityPack;
using Microsoft.AspNetCore.Html;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using OrchardCore.Settings;
using PV.EmailProtectionModule.Models;
using PV.EmailProtectionModule.Utilities;
using System.Net;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using System.Text.Unicode;

namespace PV.EmailProtectionModule.Services
{
    public class EmailProtectionService : IEmailProtectionService
    {
        /// <summary>HTML větší než tento limit se nezpracovává (ochrana proti zahlcení CPU/paměti).</summary>
        private const int MaxHtmlLength = 5 * 1024 * 1024;

        /// <summary>Prefix atributů, do kterých se ukládá zakódovaná původní hodnota atributu.</summary>
        public const string AttributeRestorePrefix = "data-ep-";

        /// <summary>Seznam (oddělený mezerou) atributů elementu, které klientský skript obnoví.</summary>
        public const string AttributeRestoreList = "data-ep-attrs";

        // Regex pro detekci emailových adres (s časovým limitem jako obrana proti ReDoS)
        private static readonly Regex EmailRegex = new(
            @"\b[A-Za-z0-9._%+-]+@[A-Za-z0-9.-]+\.[A-Za-z]{2,}\b",
            RegexOptions.Compiled | RegexOptions.CultureInvariant,
            TimeSpan.FromMilliseconds(250));

        private static readonly Regex AttributeNameRegex = new(@"^[a-z][a-z0-9_.-]*$", RegexOptions.CultureInvariant);

        // Atributy s URL, styly, identifikátory a interní atributy modulu se nemění
        private static readonly HashSet<string> SkippedAttributes = new(StringComparer.Ordinal)
        {
            "href", "src", "srcset", "action", "formaction", "poster", "cite", "background", "xmlns",
            "style", "class", "id", "type", "name", "rel",
            "data-encoded", "data-email-token", "data-reveal-url", "data-original-class", "data-keep-content",
            EmailProtectionUtility.ExclusionAttribute,
        };

        // Textové uzly, které se nesmí měnit: kód, formulářové prvky, hlavička (title se řeší zvlášť),
        // již chráněné elementy a části označené data-no-email-protection.
        private const string TextNodesXPath =
            "//text()[normalize-space() and not(ancestor::script or ancestor::style or ancestor::textarea" +
            " or ancestor::title or ancestor::noscript or ancestor::template or ancestor::option or ancestor::head" +
            " or ancestor::*[@data-encoded or @data-email-token or @data-no-email-protection])]";

        private static readonly JsonSerializerOptions JsonLdWriteOptions = new()
        {
            // Escapuje <, >, & atd. – výstup je bezpečný uvnitř <script>; česká diakritika zůstává čitelná
            Encoder = JavaScriptEncoder.Create(UnicodeRanges.All),
        };

        private static readonly JsonDocumentOptions JsonLdReadOptions = new()
        {
            AllowTrailingCommas = true,
            CommentHandling = JsonCommentHandling.Skip,
        };

        private readonly ISiteService _siteService;
        private readonly IEmailRevealService _revealService;
        private readonly ILogger<EmailProtectionService> _logger;
        private readonly IStringLocalizer S;

        /// <summary>
        /// Vytvoří službu ochrany e-mailů.
        /// </summary>
        /// <param name="siteService">Přístup k nastavení webu.</param>
        /// <param name="revealService">Tokeny a rate limit pro režim „Zobrazit po kliknutí“.</param>
        /// <param name="logger">Logger.</param>
        /// <param name="stringLocalizer">Lokalizace výchozích textů (náhradní text, text tlačítka).</param>
        public EmailProtectionService(
            ISiteService siteService,
            IEmailRevealService revealService,
            ILogger<EmailProtectionService> logger,
            IStringLocalizer<EmailProtectionService> stringLocalizer)
        {
            _siteService = siteService;
            _revealService = revealService;
            _logger = logger;
            S = stringLocalizer;
        }

        public async Task<bool> IsEnabledAsync()
        {
            var settings = await GetSettingsAsync();
            return settings.EnableEmailProtection;
        }

        public async Task<int> GetEncryptionKeyAsync()
        {
            var settings = await GetSettingsAsync();
            return EmailProtectionUtility.NormalizeKey(settings.EncryptionKey);
        }

        public async Task<EmailProtectionSettings> GetSettingsAsync()
        {
            var site = await _siteService.GetSiteSettingsAsync();
            return site.As<EmailProtectionSettings>() ?? new EmailProtectionSettings();
        }

        public async Task<string> ProtectEmailsInHtmlAsync(string html)
        {
            if (string.IsNullOrEmpty(html))
                return html;

            var settings = await GetSettingsAsync();
            if (!settings.EnableEmailProtection)
                return html;

            return ProtectEmailsInHtml(html, settings);
        }

        public string ProtectEmailsInHtml(string html, EmailProtectionSettings settings)
        {
            if (string.IsNullOrEmpty(html) || html.IndexOf('@') < 0)
                return html;

            if (html.Length > MaxHtmlLength)
            {
                _logger.LogWarning("EmailProtection: HTML ({Length} znaků) přesahuje limit, emaily nebudou chráněny.", html.Length);
                return html;
            }

            try
            {
                var doc = new HtmlDocument();
                doc.LoadHtml(html);
                var hasChanges = false;

                // Pořadí je důležité: nejdřív celé odkazy, pak volný text (ten přeskočí již chráněné elementy),
                // nakonec atributy (nově vytvořené elementy mají jen interní atributy, které se přeskakují).
                hasChanges |= ProcessMailtoLinks(doc, settings);
                hasChanges |= ProcessEmptyAnchors(doc, settings);
                hasChanges |= ProcessTextNodes(doc, settings);
                hasChanges |= ProcessTitle(doc);

                if (settings.ProtectAttributes)
                {
                    hasChanges |= ProcessAttributes(doc, settings);
                }

                if (settings.ProtectStructuredData)
                {
                    hasChanges |= ProcessStructuredData(doc);
                }

                return hasChanges ? doc.DocumentNode.OuterHtml : html;
            }
            catch (RegexMatchTimeoutException ex)
            {
                _logger.LogWarning(ex, "EmailProtection: vypršel časový limit regulárního výrazu, HTML ponecháno beze změny.");
                return html;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Chyba při ochraně emailových adres v HTML");
                return html;
            }
        }

        /// <summary>mailto: odkazy nahradí chráněným elementem (zachová ?subject=… i vlastní obsah odkazu).</summary>
        private bool ProcessMailtoLinks(HtmlDocument doc, EmailProtectionSettings settings)
        {
            var anchors = doc.DocumentNode.SelectNodes("//a[@href]");
            if (anchors == null)
                return false;

            var hasChanges = false;
            foreach (var anchor in anchors.ToList())
            {
                if (anchor.ParentNode == null || IsExcluded(anchor))
                    continue;

                var href = HtmlEntity.DeEntitize(anchor.GetAttributeValue("href", string.Empty)).Trim();
                if (!href.StartsWith("mailto:", StringComparison.OrdinalIgnoreCase))
                    continue;

                var target = href.Substring("mailto:".Length);
                if (string.IsNullOrWhiteSpace(target.Split('?')[0]))
                    continue;

                var element = CreateProtectedNode(doc, target, settings);

                // Vlastní obsah odkazu (např. "Napište nám" nebo ikonu) zachováme – ale jen pokud sám neobsahuje adresu.
                var innerText = HtmlEntity.DeEntitize(anchor.InnerText);
                if (!string.IsNullOrWhiteSpace(innerText) && !innerText.Contains('@'))
                {
                    element.SetAttributeValue("data-keep-content", "1");
                    foreach (var child in anchor.ChildNodes.ToList())
                    {
                        anchor.RemoveChild(child);
                        element.AppendChild(child);
                    }
                }
                else
                {
                    AppendPlaceholderText(doc, element, settings);
                }

                CopyOriginalClass(anchor, element);
                anchor.ParentNode.ReplaceChild(element, anchor);
                hasChanges = true;
            }

            return hasChanges;
        }

        /// <summary>&lt;a&gt; bez href, jehož jediný obsah je emailová adresa.</summary>
        private bool ProcessEmptyAnchors(HtmlDocument doc, EmailProtectionSettings settings)
        {
            var anchors = doc.DocumentNode.SelectNodes("//a[not(@href) or normalize-space(@href)='']");
            if (anchors == null)
                return false;

            var hasChanges = false;
            foreach (var anchor in anchors.ToList())
            {
                if (anchor.ParentNode == null || IsExcluded(anchor) ||
                    anchor.Attributes.Contains("data-encoded") || anchor.Attributes.Contains("data-email-token"))
                    continue;

                var text = HtmlEntity.DeEntitize(anchor.InnerText).Trim();
                var match = EmailRegex.Match(text);
                if (!match.Success || match.Value != text)
                    continue;

                var element = CreateProtectedNode(doc, match.Value, settings);
                AppendPlaceholderText(doc, element, settings);
                CopyOriginalClass(anchor, element);
                anchor.ParentNode.ReplaceChild(element, anchor);
                hasChanges = true;
            }

            return hasChanges;
        }

        /// <summary>Emaily ve volném textu (včetně textu odkazů na http(s) a jiné stránky).</summary>
        private bool ProcessTextNodes(HtmlDocument doc, EmailProtectionSettings settings)
        {
            var textNodes = doc.DocumentNode.SelectNodes(TextNodesXPath);
            if (textNodes == null)
                return false;

            var hasChanges = false;
            foreach (var node in textNodes.ToList())
            {
                if (node is not HtmlTextNode textNode || node.ParentNode == null)
                    continue;

                // Pracujeme se surovým (nedekódovaným) textem, aby se entity jako &lt; nikdy nezměnily na značky.
                var text = textNode.Text;
                if (text.IndexOf('@') < 0)
                    continue;

                var matches = EmailRegex.Matches(text);
                if (matches.Count == 0)
                    continue;

                var parent = node.ParentNode;
                var lastIndex = 0;

                foreach (Match match in matches)
                {
                    if (match.Index > lastIndex)
                    {
                        parent.InsertBefore(doc.CreateTextNode(text.Substring(lastIndex, match.Index - lastIndex)), node);
                    }

                    var element = CreateProtectedNode(doc, match.Value, settings);
                    AppendPlaceholderText(doc, element, settings);
                    parent.InsertBefore(element, node);

                    lastIndex = match.Index + match.Length;
                }

                if (lastIndex < text.Length)
                {
                    parent.InsertBefore(doc.CreateTextNode(text.Substring(lastIndex)), node);
                }

                parent.RemoveChild(node);
                hasChanges = true;
            }

            return hasChanges;
        }

        /// <summary>&lt;title&gt; – adresu nelze obnovit skriptem (čtou ji hlavně roboti), proto se trvale nahradí.</summary>
        private static bool ProcessTitle(HtmlDocument doc)
        {
            var titleTexts = doc.DocumentNode.SelectNodes("//title/text()");
            if (titleTexts == null)
                return false;

            var hasChanges = false;
            foreach (var node in titleTexts.ToList())
            {
                if (node is not HtmlTextNode textNode || textNode.Text.IndexOf('@') < 0 || IsExcluded(node))
                    continue;

                var replaced = EmailRegex.Replace(textNode.Text, EmailProtectionUtility.AttributePlaceholder);
                if (!string.Equals(replaced, textNode.Text, StringComparison.Ordinal))
                {
                    textNode.Text = replaced;
                    hasChanges = true;
                }
            }

            return hasChanges;
        }

        /// <summary>
        /// Atributy (title, alt, value, placeholder, aria-*, data-*, content…).
        /// V &lt;head&gt; a &lt;meta&gt; se adresa trvale nahradí; jinde se původní hodnota uloží zakódovaná
        /// (XOR) do data-ep-* a klientský skript ji po načtení obnoví.
        /// </summary>
        private static bool ProcessAttributes(HtmlDocument doc, EmailProtectionSettings settings)
        {
            var elements = doc.DocumentNode.SelectNodes("//*[@*]");
            if (elements == null)
                return false;

            var hasChanges = false;
            foreach (var element in elements.ToList())
            {
                if (element.Name is "script" or "style" || IsExcluded(element))
                    continue;

                var permanent = element.Name == "meta" || element.Name == "head" || element.Ancestors("head").Any();
                var restored = new List<string>();

                foreach (var attribute in element.Attributes.ToList())
                {
                    var name = attribute.Name.ToLowerInvariant();
                    if (!ShouldProcessAttribute(name))
                        continue;

                    var value = attribute.DeEntitizeValue;
                    if (string.IsNullOrEmpty(value) || value.IndexOf('@') < 0)
                        continue;

                    var replaced = EmailRegex.Replace(value, EmailProtectionUtility.AttributePlaceholder);
                    if (string.Equals(replaced, value, StringComparison.Ordinal))
                        continue;

                    if (!permanent)
                    {
                        element.SetAttributeValue(AttributeRestorePrefix + name, EmailProtectionUtility.EncodeEmail(value, settings.EncryptionKey));
                        restored.Add(name);
                    }

                    // HAP při výstupu escapuje jen uvozovky – hodnotu proto předáváme již HTML-zakódovanou
                    element.SetAttributeValue(attribute.Name, WebUtility.HtmlEncode(replaced));
                    hasChanges = true;
                }

                if (restored.Count > 0)
                {
                    element.SetAttributeValue(AttributeRestoreList, string.Join(' ', restored));
                }
            }

            return hasChanges;
        }

        private static bool ShouldProcessAttribute(string name)
            => AttributeNameRegex.IsMatch(name) &&
               !name.StartsWith("on", StringComparison.Ordinal) &&
               !name.StartsWith(AttributeRestorePrefix, StringComparison.Ordinal) &&
               !SkippedAttributes.Contains(name);

        /// <summary>
        /// JSON-LD (schema.org): vlastnosti, jejichž hodnotou je jen adresa (např. "email"), se odstraní;
        /// adresy uvnitř delšího textu se nahradí zástupným textem.
        /// </summary>
        private bool ProcessStructuredData(HtmlDocument doc)
        {
            var scripts = doc.DocumentNode.SelectNodes("//script[@type]");
            if (scripts == null)
                return false;

            var hasChanges = false;
            foreach (var script in scripts.ToList())
            {
                var type = script.GetAttributeValue("type", string.Empty).Trim();
                if (!type.Equals("application/ld+json", StringComparison.OrdinalIgnoreCase) || IsExcluded(script))
                    continue;

                var raw = script.InnerHtml;
                if (raw.IndexOf('@') < 0)
                    continue;

                string? cleaned = null;
                try
                {
                    var root = JsonNode.Parse(raw, documentOptions: JsonLdReadOptions);
                    if (root != null && CleanJson(root))
                    {
                        cleaned = root.ToJsonString(JsonLdWriteOptions);
                    }
                }
                catch (JsonException ex)
                {
                    _logger.LogDebug(ex, "EmailProtection: JSON-LD nelze načíst, adresy se nahradí v textu.");
                    var replaced = EmailRegex.Replace(raw, EmailProtectionUtility.AttributePlaceholder);
                    if (!string.Equals(replaced, raw, StringComparison.Ordinal))
                    {
                        cleaned = replaced;
                    }
                }

                if (cleaned != null)
                {
                    script.RemoveAllChildren();
                    script.AppendChild(doc.CreateTextNode(cleaned));
                    hasChanges = true;
                }
            }

            return hasChanges;
        }

        private static bool CleanJson(JsonNode node)
        {
            var changed = false;

            switch (node)
            {
                case JsonObject obj:
                    foreach (var (key, child) in obj.ToList())
                    {
                        if (child is JsonValue value && value.TryGetValue<string>(out var text))
                        {
                            if (IsBareEmail(text))
                            {
                                obj.Remove(key);
                                changed = true;
                            }
                            else if (text.IndexOf('@') >= 0)
                            {
                                var replaced = EmailRegex.Replace(text, EmailProtectionUtility.AttributePlaceholder);
                                if (!string.Equals(replaced, text, StringComparison.Ordinal))
                                {
                                    obj[key] = JsonValue.Create(replaced);
                                    changed = true;
                                }
                            }
                        }
                        else if (child != null)
                        {
                            changed |= CleanJson(child);
                        }
                    }
                    break;

                case JsonArray array:
                    for (var i = array.Count - 1; i >= 0; i--)
                    {
                        var child = array[i];
                        if (child is JsonValue value && value.TryGetValue<string>(out var text))
                        {
                            if (IsBareEmail(text))
                            {
                                array.RemoveAt(i);
                                changed = true;
                            }
                            else if (text.IndexOf('@') >= 0)
                            {
                                var replaced = EmailRegex.Replace(text, EmailProtectionUtility.AttributePlaceholder);
                                if (!string.Equals(replaced, text, StringComparison.Ordinal))
                                {
                                    array[i] = JsonValue.Create(replaced);
                                    changed = true;
                                }
                            }
                        }
                        else if (child != null)
                        {
                            changed |= CleanJson(child);
                        }
                    }
                    break;
            }

            return changed;
        }

        private static bool IsBareEmail(string text)
        {
            var candidate = text.Trim();
            if (candidate.StartsWith("mailto:", StringComparison.OrdinalIgnoreCase))
            {
                candidate = candidate.Substring("mailto:".Length).Split('?')[0];
            }

            var match = EmailRegex.Match(candidate);
            return match.Success && match.Value == candidate;
        }

        private static bool IsExcluded(HtmlNode node)
        {
            for (var current = node; current != null; current = current.ParentNode)
            {
                if (current.NodeType == HtmlNodeType.Element && current.Attributes.Contains(EmailProtectionUtility.ExclusionAttribute))
                    return true;
            }

            return false;
        }

        /// <summary>Vytvoří prázdný chráněný element podle zvoleného režimu.</summary>
        private HtmlNode CreateProtectedNode(HtmlDocument doc, string email, EmailProtectionSettings settings)
        {
            var span = doc.CreateElement("span");
            span.AddClass(EmailProtectionUtility.BaseCssClass);

            var customClass = EmailProtectionUtility.NormalizeCssClass(settings.ProtectedEmailClass);
            if (!string.Equals(customClass, EmailProtectionUtility.BaseCssClass, StringComparison.Ordinal))
            {
                span.AddClass(customClass);
            }

            if (settings.ProtectionMode == EmailProtectionMode.RevealOnClick)
            {
                span.SetAttributeValue("role", "button");
                span.SetAttributeValue("tabindex", "0");
                // Token je base64url (bezpečné znaky), URL kódujeme kvůli PathBase tenanta
                span.SetAttributeValue("data-email-token", _revealService.CreateToken(email));
                span.SetAttributeValue("data-reveal-url", WebUtility.HtmlEncode(_revealService.GetRevealUrl()));
            }
            else
            {
                span.SetAttributeValue("data-encoded", EmailProtectionUtility.EncodeEmail(email, settings.EncryptionKey));
            }

            return span;
        }

        /// <summary>Zástupný text se vkládá vždy jako prostý text (escapovaný), nikdy jako HTML.</summary>
        private void AppendPlaceholderText(HtmlDocument doc, HtmlNode element, EmailProtectionSettings settings)
        {
            element.AppendChild(doc.CreateTextNode(WebUtility.HtmlEncode(GetPlaceholderText(settings))));
        }

        private string GetPlaceholderText(EmailProtectionSettings settings)
            => settings.ProtectionMode == EmailProtectionMode.RevealOnClick
                ? GetRevealText(settings)
                : GetFallbackText(settings);

        /// <summary>
        /// Náhradní text z nastavení, nebo lokalizovaný výchozí text, pokud je nastavení prázdné.
        /// </summary>
        /// <param name="settings">Nastavení modulu.</param>
        /// <returns>Prostý text (neescapovaný).</returns>
        private string GetFallbackText(EmailProtectionSettings settings)
            => string.IsNullOrWhiteSpace(settings.FallbackText)
                ? S["[Email protected from spam bots]"].Value
                : settings.FallbackText;

        /// <summary>
        /// Text tlačítka z nastavení, nebo lokalizovaný výchozí text, pokud je nastavení prázdné.
        /// </summary>
        /// <param name="settings">Nastavení modulu.</param>
        /// <returns>Prostý text (neescapovaný).</returns>
        private string GetRevealText(EmailProtectionSettings settings)
            => string.IsNullOrWhiteSpace(settings.RevealText)
                ? S["Show email"].Value
                : settings.RevealText;

        private static void CopyOriginalClass(HtmlNode anchor, HtmlNode element)
        {
            var classes = HtmlEntity.DeEntitize(anchor.GetAttributeValue("class", string.Empty));
            if (!string.IsNullOrWhiteSpace(classes))
            {
                // HAP při výstupu escapuje jen uvozovky – hodnotu proto předáváme již HTML-zakódovanou
                element.SetAttributeValue("data-original-class", WebUtility.HtmlEncode(classes));
            }
        }

        public string EncodeEmail(string email, int key)
            => EmailProtectionUtility.EncodeEmail(email, key);

        /// <inheritdoc/>
        public Task<string> CreateProtectedEmailElementAsync(string email)
            => CreateProtectedEmailElementAsync(email, null, null);

        /// <inheritdoc/>
        public Task<string> CreateProtectedEmailElementAsync(string email, EmailProtectionMode? mode)
            => CreateProtectedEmailElementAsync(email, mode, null);

        /// <inheritdoc/>
        public async Task<string> CreateProtectedEmailElementAsync(string email, EmailProtectionMode? mode, bool? showIcon)
        {
            if (string.IsNullOrEmpty(email))
                return string.Empty;

            var settings = await GetSettingsAsync();

            if (!settings.EnableEmailProtection)
                return EmailProtectionUtility.ToHtmlString(EmailProtectionUtility.CreatePlainMailtoLink(email));

            var effectiveMode = mode ?? settings.ProtectionMode;

            var content = new HtmlContentBuilder();
            if (showIcon ?? settings.ShowEmailIcon)
            {
                content.AppendHtml(@"<i class=""bi bi-envelope"" aria-hidden=""true""></i> ");
            }

            if (effectiveMode == EmailProtectionMode.RevealOnClick)
            {
                content.Append(GetRevealText(settings));
                var reveal = EmailProtectionUtility.CreateRevealElement(
                    _revealService.CreateToken(email), _revealService.GetRevealUrl(), settings.ProtectedEmailClass, content);
                return EmailProtectionUtility.ToHtmlString(reveal);
            }

            content.Append(GetFallbackText(settings));
            var element = EmailProtectionUtility.CreateProtectedElement(email, settings.ProtectedEmailClass, content, settings.EncryptionKey);
            return EmailProtectionUtility.ToHtmlString(element);
        }
    }
}
