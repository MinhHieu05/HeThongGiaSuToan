using System.Security.Claims;
using HeThongGiaSuToan.Web.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;

namespace HeThongGiaSuToan.Web.Authorization;

public sealed class RequirePermissionAttribute : AuthorizeAttribute
{
    private const string PolicyPrefix = "Permission:";

    public RequirePermissionAttribute(string permissionCode)
    {
        Policy = $"{PolicyPrefix}{permissionCode}";
    }

    internal static bool TryGetPermissionCode(string policyName, out string permissionCode)
    {
        if (policyName.StartsWith(PolicyPrefix, StringComparison.Ordinal))
        {
            permissionCode = policyName[PolicyPrefix.Length..];
            return permissionCode.Length > 0;
        }

        permissionCode = string.Empty;
        return false;
    }
}

public sealed record PermissionRequirement(string PermissionCode) : IAuthorizationRequirement;

public sealed class PermissionPolicyProvider : DefaultAuthorizationPolicyProvider
{
    public PermissionPolicyProvider(Microsoft.Extensions.Options.IOptions<AuthorizationOptions> options)
        : base(options)
    {
    }

    public override Task<AuthorizationPolicy?> GetPolicyAsync(string policyName)
    {
        if (!RequirePermissionAttribute.TryGetPermissionCode(policyName, out var permissionCode))
        {
            return base.GetPolicyAsync(policyName);
        }

        var policy = new AuthorizationPolicyBuilder()
            .RequireAuthenticatedUser()
            .AddRequirements(new PermissionRequirement(permissionCode))
            .Build();
        return Task.FromResult<AuthorizationPolicy?>(policy);
    }
}

public sealed class PermissionAuthorizationHandler : AuthorizationHandler<PermissionRequirement>
{
    private readonly ApplicationDbContext _dbContext;

    public PermissionAuthorizationHandler(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    protected override async Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        PermissionRequirement requirement)
    {
        var accountIdValue = context.User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!int.TryParse(accountIdValue, out var accountId))
        {
            return;
        }

        var hasPermission = await (
            from accountRole in _dbContext.AccountRoles.AsNoTracking()
            join rolePermission in _dbContext.RolePermissions.AsNoTracking()
                on accountRole.MaVaiTro equals rolePermission.MaVaiTro
            join permission in _dbContext.Permissions.AsNoTracking()
                on rolePermission.MaQuyen equals permission.MaQuyen
            join account in _dbContext.TaiKhoans.AsNoTracking()
                on accountRole.MaTaiKhoan equals account.MaTaiKhoan
            where accountRole.MaTaiKhoan == accountId &&
                  account.TrangThai == "HoatDong" &&
                  permission.MaQuyenCode == requirement.PermissionCode
            select permission.MaQuyen)
            .AnyAsync();

        if (hasPermission)
        {
            context.Succeed(requirement);
        }
    }
}
