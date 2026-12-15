using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using PV.EmailProtectionModule.Services;

namespace PV.EmailProtectionModule.Controllers
{
    /// <summary>
    /// Veřejný endpoint režimu "Zobrazit po kliknutí". Vrací adresu pro platný šifrovaný token.
    /// </summary>
    /// <remarks>
    /// Antiforgery token se nevyžaduje záměrně: odpověď nic nemění a cizí web ji kvůli same-origin policy
    /// nepřečte (vlastní hlavička + JSON vynutí CORS preflight, který server nepovolí). Vyžadování
    /// antiforgery tokenu by navíc rozbilo stránky servírované z cache.
    /// </remarks>
    [IgnoreAntiforgeryToken]
    public class RevealController : Controller
    {
        public const string RequiredHeader = "X-Email-Protection";

        private readonly IEmailRevealService _revealService;
        private readonly IEmailProtectionService _emailProtectionService;

        public RevealController(IEmailRevealService revealService, IEmailProtectionService emailProtectionService)
        {
            _revealService = revealService;
            _emailProtectionService = emailProtectionService;
        }

        [HttpPost]
        public async Task<IActionResult> Index([FromBody] RevealRequest? request)
        {
            Response.Headers.CacheControl = "no-store";
            Response.Headers["X-Robots-Tag"] = "noindex, nofollow";

            if (!string.Equals(Request.Headers[RequiredHeader], "1", StringComparison.Ordinal) ||
                string.IsNullOrEmpty(request?.Token) ||
                request.Token.Length > EmailRevealService.MaxTokenLength)
            {
                return BadRequest();
            }

            var settings = await _emailProtectionService.GetSettingsAsync();
            if (!_revealService.TryConsumeQuota(HttpContext, settings))
            {
                Response.Headers.RetryAfter = (Math.Clamp(settings.RevealWindowMinutes, 1, 1440) * 60).ToString();
                return StatusCode(StatusCodes.Status429TooManyRequests);
            }

            var email = _revealService.ReadToken(request.Token);
            if (string.IsNullOrEmpty(email))
            {
                return BadRequest();
            }

            return Json(new { email });
        }

        public sealed class RevealRequest
        {
            public string? Token { get; set; }
        }
    }
}
