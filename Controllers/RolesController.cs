using HeThongGiaSuToan.Web.Authorization;
using HeThongGiaSuToan.Web.Data;
using HeThongGiaSuToan.Web.Models;
using HeThongGiaSuToan.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HeThongGiaSuToan.Web.Controllers;

[RequirePermission(PermissionCodes.RolesManage)]
public class RolesController : Controller
{
    private readonly ApplicationDbContext _dbContext;

    public RolesController(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        return View(new AccessRolesViewModel
        {
            Roles = await _dbContext.AccessRoles
                .AsNoTracking()
                .Include(item => item.RolePermissions)
                    .ThenInclude(item => item.Permission)
                .OrderBy(item => item.TenVaiTro)
                .ToListAsync(),
            Permissions = await _dbContext.Permissions
                .AsNoTracking()
                .OrderBy(item => item.MaQuyen)
                .ToListAsync()
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Save(
        int? id,
        string? name,
        string? description,
        int[]? permissionIds)
    {
        var normalizedName = name?.Trim();
        var normalizedDescription = description?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(normalizedName) ||
            normalizedName.Length > 80 ||
            normalizedDescription.Length > 250)
        {
            TempData["ErrorMessage"] = "Tên vai trò là bắt buộc (tối đa 80 ký tự); mô tả tối đa 250 ký tự.";
            return RedirectToAction(nameof(Index));
        }

        var role = id.HasValue
            ? await _dbContext.AccessRoles
                .Include(item => item.RolePermissions)
                .SingleOrDefaultAsync(item => item.MaVaiTro == id.Value)
            : null;
        if (id.HasValue && role is null)
        {
            return NotFound();
        }

        if (role?.LaHeThong == true && role.TenVaiTro != normalizedName)
        {
            TempData["ErrorMessage"] = "Không thể đổi tên vai trò hệ thống.";
            return RedirectToAction(nameof(Index));
        }

        var nameTaken = await _dbContext.AccessRoles.AnyAsync(item =>
            item.MaVaiTro != (id ?? 0) &&
            item.TenVaiTro.ToLower() == normalizedName.ToLower());
        if (nameTaken)
        {
            TempData["ErrorMessage"] = "Tên vai trò đã tồn tại.";
            return RedirectToAction(nameof(Index));
        }

        var selectedIds = (permissionIds ?? []).Distinct().ToArray();
        var permissions = await _dbContext.Permissions
            .Where(item => selectedIds.Contains(item.MaQuyen))
            .ToListAsync();
        if (permissions.Count != selectedIds.Length)
        {
            return BadRequest("Một hoặc nhiều quyền không hợp lệ.");
        }

        await using var transaction = await _dbContext.Database.BeginTransactionAsync();
        if (role is null)
        {
            role = new AccessRole { TenVaiTro = normalizedName };
            _dbContext.AccessRoles.Add(role);
        }
        else
        {
            role.TenVaiTro = normalizedName;
            _dbContext.RolePermissions.RemoveRange(role.RolePermissions);
        }

        role.MoTa = normalizedDescription;
        foreach (var permission in permissions)
        {
            role.RolePermissions.Add(new RolePermission
            {
                AccessRole = role,
                Permission = permission
            });
        }

        await _dbContext.SaveChangesAsync();
        if (!await HasActiveRoleManagerAsync())
        {
            await transaction.RollbackAsync();
            TempData["ErrorMessage"] = "Thao tác sẽ gỡ quyền quản lý vai trò cuối cùng; thay đổi đã bị hủy.";
            return RedirectToAction(nameof(Index));
        }

        await transaction.CommitAsync();
        TempData["StatusMessage"] = "Đã lưu vai trò và quyền.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var role = await _dbContext.AccessRoles
            .Include(item => item.AccountRoles)
            .SingleOrDefaultAsync(item => item.MaVaiTro == id);
        if (role is null)
        {
            return NotFound();
        }

        if (role.LaHeThong)
        {
            TempData["ErrorMessage"] = "Không thể xóa vai trò hệ thống.";
            return RedirectToAction(nameof(Index));
        }

        if (role.AccountRoles.Count > 0)
        {
            TempData["ErrorMessage"] = "Hãy gỡ vai trò khỏi các tài khoản trước khi xóa.";
            return RedirectToAction(nameof(Index));
        }

        await using var transaction = await _dbContext.Database.BeginTransactionAsync();
        _dbContext.AccessRoles.Remove(role);
        await _dbContext.SaveChangesAsync();
        if (!await HasActiveRoleManagerAsync())
        {
            await transaction.RollbackAsync();
            TempData["ErrorMessage"] = "Không thể xóa vai trò quản lý vai trò cuối cùng đang hoạt động.";
            return RedirectToAction(nameof(Index));
        }

        await transaction.CommitAsync();
        TempData["StatusMessage"] = "Đã xóa vai trò.";
        return RedirectToAction(nameof(Index));
    }

    private Task<bool> HasActiveRoleManagerAsync()
    {
        return (
            from accountRole in _dbContext.AccountRoles.AsNoTracking()
            join rolePermission in _dbContext.RolePermissions.AsNoTracking()
                on accountRole.MaVaiTro equals rolePermission.MaVaiTro
            join permission in _dbContext.Permissions.AsNoTracking()
                on rolePermission.MaQuyen equals permission.MaQuyen
            join account in _dbContext.TaiKhoans.AsNoTracking()
                on accountRole.MaTaiKhoan equals account.MaTaiKhoan
            where account.TrangThai == "HoatDong" &&
                  permission.MaQuyenCode == PermissionCodes.RolesManage
            select account.MaTaiKhoan)
            .AnyAsync();
    }
}
