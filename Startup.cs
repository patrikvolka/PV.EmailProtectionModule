using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using OrchardCore.DisplayManagement.Handlers;
using OrchardCore.DisplayManagement.Implementation;
using OrchardCore.Modules;
using OrchardCore.Navigation;
using OrchardCore.ResourceManagement;
using OrchardCore.Security.Permissions;
using PV.EmailProtectionModule.Drivers;
using PV.EmailProtectionModule.Filters;
using PV.EmailProtectionModule.Services;

namespace PV.EmailProtectionModule
{
    public class Startup : StartupBase
    {
        public override void ConfigureServices(IServiceCollection services)
        {
            // Základní služby pro ochranu emailů
            services.AddScoped<IEmailProtectionService, EmailProtectionService>();

            // Režim "Zobrazit po kliknutí" (šifrované tokeny + rate limit)
            services.AddMemoryCache();
            services.AddScoped<IEmailRevealService, EmailRevealService>();

            // Registrace filtru jako služby, aby mohl být vytvořen přes DI (potřebuje závislosti)
            services.AddScoped<EmailProtectionResourceFilter>();

            // Automatické enkódování emailů ve všech shape výstupech
            services.AddScoped<IShapeDisplayEvents, EmailProtectionShapeEvents>();
            
            // Navigace v admin menu
            services.AddNavigationProvider<AdminMenu>();
            
            // Oprávnění
            services.AddPermissionProvider<Permissions>();

            // Display Driver pro nastavení
            services.AddSiteDisplayDriver<EmailProtectionSettingsDisplayDriver>();
            
            // Statické zdroje (CSS/JS)
            services.AddTransient<IConfigureOptions<ResourceManagementOptions>, Configuration.ResourceManifest>();

            services.Configure<MvcOptions>(options =>
            {
                // Použij AddService aby MVC vytvořil filtr přes DI
                options.Filters.AddService<EmailProtectionResourceFilter>();
            });
        }

        public override void Configure(IApplicationBuilder builder, IEndpointRouteBuilder routes, IServiceProvider serviceProvider)
        {
            // Ochrana emailů probíhá v EmailProtectionShapeEvents (výstup shapes) a resources registruje
            // EmailProtectionResourceFilter. Dřívější middleware bufferoval všechny odpovědi (i velké soubory),
            // a proto byl odstraněn.
            routes.MapAreaControllerRoute(
                name: "EmailProtection",
                areaName: "PV.EmailProtectionModule",
                pattern: "Admin/EmailProtection/{action}",
                defaults: new { controller = "Admin", action = "EmailProtectionInfo" }
            );

            // Veřejný endpoint režimu "Zobrazit po kliknutí" (POST, JSON)
            routes.MapAreaControllerRoute(
                name: "EmailProtectionReveal",
                areaName: "PV.EmailProtectionModule",
                pattern: EmailRevealService.RevealPath.TrimStart('/'),
                defaults: new { controller = "Reveal", action = "Index" }
            );
        }
    }
}