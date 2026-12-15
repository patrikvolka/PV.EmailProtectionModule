using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OrchardCore.Admin;
using PV.EmailProtectionModule.Services;

namespace PV.EmailProtectionModule.Controllers
{
    /// <summary>
    /// Informační stránka modulu. Nastavení se edituje výhradně přes Site Settings
    /// (EmailProtectionSettingsDisplayDriver) – dřívější duplicitní akce Settings/TestProtection byly odstraněny.
    /// </summary>
    [Admin]
    public class AdminController : Controller
    {
        private readonly IEmailProtectionService _emailProtectionService;
        private readonly IAuthorizationService _authorizationService;

        /// <summary>
        /// Vytvoří controller informační stránky.
        /// </summary>
        /// <param name="emailProtectionService">Služba ochrany e-mailů (čtení nastavení).</param>
        /// <param name="authorizationService">Kontrola oprávnění.</param>
        public AdminController(
            IEmailProtectionService emailProtectionService,
            IAuthorizationService authorizationService)
        {
            _emailProtectionService = emailProtectionService;
            _authorizationService = authorizationService;
        }

        /// <summary>
        /// Zobrazí informační stránku s aktuálním stavem nastavení, popisem režimů a návodem k použití.
        /// </summary>
        /// <returns>View s modelem <see cref="Models.EmailProtectionSettings"/>, nebo Forbid bez oprávnění.</returns>
        public async Task<IActionResult> EmailProtectionInfo()
        {
            if (!await _authorizationService.AuthorizeAsync(User, Permissions.ManageEmailProtection))
            {
                return Forbid();
            }

            var settings = await _emailProtectionService.GetSettingsAsync();
            return View(settings);
        }
    }
}
