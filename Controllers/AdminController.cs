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

        public AdminController(
            IEmailProtectionService emailProtectionService,
            IAuthorizationService authorizationService)
        {
            _emailProtectionService = emailProtectionService;
            _authorizationService = authorizationService;
        }

        public async Task<IActionResult> EmailProtectionInfo()
        {
            // Kontrola oprávnění pomocí OrchardCore Permission systému
            if (!await _authorizationService.AuthorizeAsync(User, Permissions.ManageEmailProtection))
            {
                return Forbid();
            }

            var isEnabled = await _emailProtectionService.IsEnabledAsync();
            ViewData["IsEnabled"] = isEnabled;
            return View();
        }
    }
}
