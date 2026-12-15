using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Localization;
using OrchardCore.Navigation;
using PV.EmailProtectionModule.Drivers;

namespace PV.EmailProtectionModule
{
    public sealed class AdminMenu(IStringLocalizer<AdminMenu> stringLocalizer) : AdminNavigationProvider
    {
        internal readonly IStringLocalizer S = stringLocalizer;

        protected override ValueTask BuildAsync(NavigationBuilder builder)
        {
            builder
                .Add(S["Settings"], adminSettings => adminSettings
                    .Add(S["Security"], configuration => configuration
                        .Add(S["Email Protection"], S["Email Protection"].Value,
                            protection => protection
                                .Add(S["Protection settings"], S["Protection settings"].Value, entry =>
                                    entry
                                        .Action("Index", "Admin", _routeValues)
                                        .Permission(Permissions.ManageEmailProtection)
                                        .LocalNav()
                                )
                                .Add(S["Information"], S["Information"].Value, entry =>
                                    entry
                                        .Action("EmailProtectionInfo", "Admin", new { area = "PV.EmailProtectionModule" })
                                        .Permission(Permissions.ManageEmailProtection)
                                        .LocalNav()
                                )
                        )
                    )
                );

            return ValueTask.CompletedTask;
        }

        private static readonly RouteValueDictionary _routeValues = new()
    {
        {"area", "OrchardCore.Settings"},
        {"groupId", EmailProtectionSettingsDisplayDriver.GroupId},
    };
    }
}
