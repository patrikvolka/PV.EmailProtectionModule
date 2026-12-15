using OrchardCore;
using OrchardCore.Security.Permissions;

namespace PV.EmailProtectionModule
{
    public sealed class Permissions : IPermissionProvider
    {
        public static readonly Permission ManageEmailProtection = new("ManageEmailProtection", "Manage Email Protection settings", isSecurityCritical: true);

        private readonly IEnumerable<Permission> _allPermissions =
        [
            ManageEmailProtection,
        ];

        public Task<IEnumerable<Permission>> GetPermissionsAsync()
        => Task.FromResult(_allPermissions);

        public IEnumerable<PermissionStereotype> GetDefaultStereotypes() =>
        [
            new PermissionStereotype{
                Name = OrchardCoreConstants.Roles.Administrator,
                Permissions = _allPermissions,
            },
        ];
    }
}
