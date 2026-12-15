using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Http;
using OrchardCore.Admin;
using OrchardCore.DisplayManagement.Implementation;
using PV.EmailProtectionModule.Utilities;

namespace PV.EmailProtectionModule.Services
{
    /// <summary>
    /// Shape Events pro automatické enkódování emailů ve výstupu shapes (nahrazuje dřívější middleware,
    /// který bufferoval všechny HTTP odpovědi). Zpracování je idempotentní, takže vnořené shapes
    /// mohou projít opakovaně bez vedlejších efektů.
    /// </summary>
    public class EmailProtectionShapeEvents : IShapeDisplayEvents
    {
        private readonly IEmailProtectionService _emailProtectionService;
        private readonly IHttpContextAccessor _httpContextAccessor;

        public EmailProtectionShapeEvents(IEmailProtectionService emailProtectionService, IHttpContextAccessor httpContextAccessor)
        {
            _emailProtectionService = emailProtectionService;
            _httpContextAccessor = httpContextAccessor;
        }

        public Task DisplayingAsync(ShapeDisplayContext context) => Task.CompletedTask;

        public Task DisplayingFinalizedAsync(ShapeDisplayContext context) => Task.CompletedTask;

        public async Task DisplayedAsync(ShapeDisplayContext context)
        {
            if (context.ChildContent == null)
                return;

            // Nikdy neměnit výstup administrace (editory obsahu, nastavení, …)
            var httpContext = _httpContextAccessor.HttpContext;
            if (httpContext == null || AdminAttribute.IsApplied(httpContext))
                return;

            var settings = await _emailProtectionService.GetSettingsAsync();
            if (!settings.EnableEmailProtection || !settings.AutoDetectEmails)
                return;

            // ChildContent nemusí být HtmlString (ToString() by vrátil název typu) – vyrenderovat korektně
            var html = context.ChildContent is HtmlString htmlString
                ? htmlString.Value
                : EmailProtectionUtility.ToHtmlString(context.ChildContent);

            if (string.IsNullOrEmpty(html) || html.IndexOf('@') < 0)
                return;

            var processedHtml = _emailProtectionService.ProtectEmailsInHtml(html, settings);

            if (!ReferenceEquals(processedHtml, html))
            {
                context.ChildContent = new HtmlString(processedHtml);
            }
        }
    }
}
