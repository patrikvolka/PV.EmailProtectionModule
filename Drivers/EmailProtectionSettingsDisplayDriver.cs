using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using OrchardCore.DisplayManagement.Entities;
using OrchardCore.DisplayManagement.Handlers;
using OrchardCore.DisplayManagement.Views;
using OrchardCore.Environment.Shell;
using OrchardCore.Settings;
using PV.EmailProtectionModule.Models;
using PV.EmailProtectionModule.Utilities;
using PV.EmailProtectionModule.ViewModels;

namespace PV.EmailProtectionModule.Drivers
{
    public sealed class EmailProtectionSettingsDisplayDriver : SiteDisplayDriver<EmailProtectionSettings>
    {
        public const string GroupId = "emailprotection";

        private readonly IShellReleaseManager _shellReleaseManager;
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly IAuthorizationService _authorizationService;

        public EmailProtectionSettingsDisplayDriver(
            IShellReleaseManager shellReleaseManager,
            IHttpContextAccessor httpContextAccessor,
            IAuthorizationService authorizationService
        )
        {
            _shellReleaseManager = shellReleaseManager;
            _httpContextAccessor = httpContextAccessor;
            _authorizationService = authorizationService;
        }

        protected override string SettingsGroupId => GroupId;

        public override async Task<IDisplayResult> EditAsync(ISite site, EmailProtectionSettings settings, BuildEditorContext context)
        {
            var user = _httpContextAccessor.HttpContext?.User;

            if (!await _authorizationService.AuthorizeAsync(user, Permissions.ManageEmailProtection))
            {
                return null;
            }

            context.AddTenantReloadWarningWrapper();

            return Initialize<EmailProtectionSettingsViewModel>("EmailProtectionSettings_Edit", model =>
            {
                model.EnableEmailProtection = settings.EnableEmailProtection;
                model.ProtectionMode = settings.ProtectionMode;
                model.RevealText = settings.RevealText;
                model.RevealMaxRequests = settings.RevealMaxRequests;
                model.RevealWindowMinutes = settings.RevealWindowMinutes;
                model.ProtectAttributes = settings.ProtectAttributes;
                model.ProtectStructuredData = settings.ProtectStructuredData;
                model.EncryptionKey = settings.EncryptionKey;
                model.ProtectedEmailClass = settings.ProtectedEmailClass;
                model.FallbackText = settings.FallbackText;
                model.AutoDetectEmails = settings.AutoDetectEmails;
                model.ShowEmailIcon = settings.ShowEmailIcon;
                model.ExcludedSelectors = settings.ExcludedSelectors;
                model.EnableDebugMode = settings.EnableDebugMode;
                model.CustomJavaScript = settings.CustomJavaScript;
                model.CustomCss = settings.CustomCss;
                model.EnableCaching = settings.EnableCaching;
                model.CacheExpirationMinutes = settings.CacheExpirationMinutes;
                model.EnableLogging = settings.EnableLogging;
                model.LogLevel = settings.LogLevel;
                model.WhitelistDomains = settings.WhitelistDomains;
                model.BlacklistDomains = settings.BlacklistDomains;
            }).Location("Content:5")
                .OnGroup(GroupId);
        }

        public override async Task<IDisplayResult> UpdateAsync(ISite site, EmailProtectionSettings settings, UpdateEditorContext context)
        {
            var user = _httpContextAccessor.HttpContext?.User;

            if (!await _authorizationService.AuthorizeAsync(user, Permissions.ManageEmailProtection))
            {
                return null;
            }

            var model = new EmailProtectionSettingsViewModel();

            // Validace (DataAnnotations: rozsah klíče, tvar CSS třídy, délky) – při chybě nic neukládat
            if (!await context.Updater.TryUpdateModelAsync(model, Prefix) || !context.Updater.ModelState.IsValid)
            {
                return await EditAsync(site, settings, context);
            }

            settings.EnableEmailProtection = model.EnableEmailProtection;
            settings.ProtectionMode = Enum.IsDefined(model.ProtectionMode) ? model.ProtectionMode : EmailProtectionMode.Obfuscation;
            // Prázdný text se ukládá jako prázdný – služba pak použije lokalizovaný výchozí text
            settings.RevealText = model.RevealText?.Trim() ?? "";
            settings.RevealMaxRequests = model.RevealMaxRequests;
            settings.RevealWindowMinutes = model.RevealWindowMinutes;
            settings.ProtectAttributes = model.ProtectAttributes;
            settings.ProtectStructuredData = model.ProtectStructuredData;
            settings.EncryptionKey = EmailProtectionUtility.NormalizeKey(model.EncryptionKey);
            settings.ProtectedEmailClass = EmailProtectionUtility.NormalizeCssClass(model.ProtectedEmailClass?.Trim());
            settings.FallbackText = model.FallbackText?.Trim() ?? "";
            settings.AutoDetectEmails = model.AutoDetectEmails;
            settings.ShowEmailIcon = model.ShowEmailIcon;
            settings.ExcludedSelectors = model.ExcludedSelectors ?? "";
            settings.EnableDebugMode = model.EnableDebugMode;
            settings.CustomJavaScript = model.CustomJavaScript ?? "";
            settings.CustomCss = model.CustomCss ?? "";
            settings.EnableCaching = model.EnableCaching;
            settings.CacheExpirationMinutes = model.CacheExpirationMinutes;
            settings.EnableLogging = model.EnableLogging;
            settings.LogLevel = model.LogLevel;
            settings.WhitelistDomains = model.WhitelistDomains ?? "";
            settings.BlacklistDomains = model.BlacklistDomains ?? "";

            _shellReleaseManager.RequestRelease();

            return await EditAsync(site, settings, context);
        }
    }
}
