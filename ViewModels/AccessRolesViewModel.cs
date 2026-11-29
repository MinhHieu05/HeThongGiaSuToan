using HeThongGiaSuToan.Web.Models;

namespace HeThongGiaSuToan.Web.ViewModels;

public class AccessRolesViewModel
{
    public IReadOnlyList<AccessRole> Roles { get; init; } = [];
    public IReadOnlyList<Permission> Permissions { get; init; } = [];
}
