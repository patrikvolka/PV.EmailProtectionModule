using Microsoft.Extensions.Options;
using OrchardCore.ResourceManagement;

namespace PV.EmailProtectionModule.Configuration
{
    public class ResourceManifest : IConfigureOptions<ResourceManagementOptions>
    {
        public void Configure(ResourceManagementOptions options)
        {
            var manifest = new OrchardCore.ResourceManagement.ResourceManifest();

            manifest
                .DefineScript("EmailProtection")
                .SetUrl("~/PV.EmailProtectionModule/js/email-protection.js");

            manifest
                .DefineStyle("EmailProtection")
                .SetUrl("~/PV.EmailProtectionModule/css/email-protection.css");

            options.ResourceManifests.Add(manifest);
        }
    }
}