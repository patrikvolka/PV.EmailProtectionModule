using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.Logging;
using OrchardCore.Admin;
using OrchardCore.ResourceManagement;
using PV.EmailProtectionModule.Services;

namespace PV.EmailProtectionModule.Filters
{
    /// <summary>
    /// Na veřejných stránkách zaregistruje CSS a JS dekodér přes resource manager
    /// (nahrazuje dřívější ruční vkládání tagů v middleware).
    /// </summary>
    public class EmailProtectionResourceFilter : IAsyncResourceFilter
    {
        private readonly IEmailProtectionService _emailProtectionService;
        private readonly IResourceManager _resourceManager;
        private readonly ILogger<EmailProtectionResourceFilter> _logger;

        public EmailProtectionResourceFilter(
            IEmailProtectionService emailProtectionService,
            IResourceManager resourceManager,
            ILogger<EmailProtectionResourceFilter> logger)
        {
            _emailProtectionService = emailProtectionService;
            _resourceManager = resourceManager;
            _logger = logger;
        }

        public async Task OnResourceExecutionAsync(ResourceExecutingContext context, ResourceExecutionDelegate next)
        {
            try
            {
                var isAdmin = AdminAttribute.IsApplied(context.HttpContext) ||
                    context.ActionDescriptor.EndpointMetadata.Any(m => m is AdminAttribute);

                if (!isAdmin && await _emailProtectionService.IsEnabledAsync())
                {
                    _resourceManager.RegisterResource("stylesheet", "EmailProtection");
                    _resourceManager.RegisterResource("script", "EmailProtection").AtFoot();
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "EmailProtection: chyba při registraci resources");
            }

            await next();
        }
    }
}
