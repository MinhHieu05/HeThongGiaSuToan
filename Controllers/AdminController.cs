using System.Security.Claims;
using HeThongGiaSuToan.Web.Authorization;
using HeThongGiaSuToan.Web.Data;
using HeThongGiaSuToan.Web.Models;
using HeThongGiaSuToan.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HeThongGiaSuToan.Web.Controllers;

public class AdminController : Controller
{
    private const string ManagerApprovalPendingStatus = "ChoXacThuc";

    private readonly ApplicationDbContext _dbContext;

    public AdminController(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    [HttpGet]
    [RequirePermission(PermissionCodes.DashboardView)]
    public async Task<IActionResult> Index()
    {
        return View(new AdminDashboardViewModel
        {
            AccountCount = await _dbContext.TaiKhoans.CountAsync(),
            PendingAccountCount = await _dbContext.TaiKhoans.CountAsync(item =>
                item.TrangThai == ManagerApprovalPendingStatus),
            PendingProfileCount = await _dbContext.HoSoCaNhans
                .CountAsync(item => item.TrangThaiDuyet == "ChoDuyet"),
            PendingEnrollmentCount = await _dbContext.DangKyHocs
                .CountAsync(item => item.TrangThai == "ChoXacNhan")
        });
    }

    [HttpGet]
    [RequirePermission(PermissionCodes.AccountsManage)]
    public async Task<IActionResult> Accounts()
    {
        return View(new AdminAccountsViewModel
        {
            Accounts = await _dbContext.TaiKhoans
                .AsNoTracking()
                .Include(item => item.AccountRoles)
                    .ThenInclude(item => item.AccessRole)
                .OrderBy(item => item.VaiTro)
                .ThenBy(item => item.TenDangNhap)
                .ToListAsync(),
            Roles = await _dbContext.AccessRoles
                .AsNoTracking()
                .OrderBy(item => item.TenVaiTro)
                .ToListAsync(),
            CurrentAccountId = GetAccountId()
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequirePermission(PermissionCodes.AccountsManage)]
    public async Task<IActionResult> ToggleAccountStatus(int id)
    {
        if (id == GetAccountId())
        {
            TempData["ErrorMessage"] = "Không thể tự khóa tài khoản đang đăng nhập.";
            return RedirectToAction(nameof(Accounts));
        }

        var account = await _dbContext.TaiKhoans.FindAsync(id);
        if (account is null)
        {
            return NotFound();
        }

        var previousStatus = account.TrangThai;
        account.TrangThai = account.TrangThai switch
        {
            "HoatDong" => "BiKhoa",
            "BiKhoa" => "HoatDong",
            _ => account.TrangThai
        };

        await using var transaction = await _dbContext.Database.BeginTransactionAsync();
        await _dbContext.SaveChangesAsync();
        if (previousStatus == "HoatDong" &&
            account.TrangThai == "BiKhoa" &&
            !await HasActiveRoleManagerAsync())
        {
            await transaction.RollbackAsync();
            TempData["ErrorMessage"] = "Không thể khóa tài khoản quản lý vai trò hoạt động cuối cùng.";
            return RedirectToAction(nameof(Accounts));
        }

        await transaction.CommitAsync();
        TempData["StatusMessage"] = account.TrangThai == "BiKhoa"
            ? "Tài khoản đã bị khóa."
            : account.TrangThai == "HoatDong"
                ? "Tài khoản đã được mở khóa."
                : "Chỉ tài khoản đang hoạt động hoặc bị khóa mới có thể đổi trạng thái.";
        return RedirectToAction(nameof(Accounts));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequirePermission(PermissionCodes.AccountsManage)]
    public async Task<IActionResult> ReviewAccount(int id, string status)
    {
        if (status is not ("HoatDong" or "BiKhoa"))
        {
            return BadRequest("Trạng thái tài khoản không hợp lệ.");
        }

        var account = await _dbContext.TaiKhoans.FindAsync(id);
        if (account is null)
        {
            return NotFound();
        }

        if (account.VaiTro is not ("GiaoVien" or "GiaSu"))
        {
            return BadRequest("Chỉ có thể duyệt tài khoản giáo viên hoặc gia sư.");
        }

        if (account.TrangThai != ManagerApprovalPendingStatus)
        {
            TempData["ErrorMessage"] = "Tài khoản này không còn ở trạng thái chờ duyệt.";
            return RedirectToAction(nameof(Accounts));
        }

        account.TrangThai = status;
        await _dbContext.SaveChangesAsync();
        TempData["StatusMessage"] = status == "HoatDong"
            ? $"Đã duyệt quyền truy cập cho tài khoản {account.TenDangNhap}."
            : $"Đã từ chối yêu cầu truy cập và khóa tài khoản {account.TenDangNhap}.";
        return RedirectToAction(nameof(Accounts));
    }

    [HttpGet]
    [RequirePermission(PermissionCodes.ProfilesManage)]
    public async Task<IActionResult> Profiles()
    {
        return View(new AdminProfilesViewModel
        {
            Profiles = await _dbContext.HoSoCaNhans
                .AsNoTracking()
                .Include(item => item.TaiKhoan)
                .Include(item => item.ThongTinChuyenMon)
                .Include(item => item.HoSoLopHocs)
                    .ThenInclude(item => item.LopHoc)
                .Include(item => item.HoSoHinhThucs)
                    .ThenInclude(item => item.HinhThucGiangDay)
                .OrderBy(item => item.TrangThaiDuyet)
                .ThenBy(item => item.HoTen)
                .ToListAsync()
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequirePermission(PermissionCodes.ProfilesManage)]
    public async Task<IActionResult> ReviewProfile(int id, string status)
    {
        if (status is not ("DaDuyet" or "TuChoi"))
        {
            return BadRequest("Trạng thái kiểm duyệt không hợp lệ.");
        }

        var profile = await _dbContext.HoSoCaNhans.FindAsync(id);
        if (profile is null)
        {
            return NotFound();
        }

        profile.TrangThaiDuyet = status;
        await _dbContext.SaveChangesAsync();
        TempData["StatusMessage"] = status == "DaDuyet"
            ? "Hồ sơ đã được duyệt và có thể hiển thị công khai."
            : "Hồ sơ đã bị từ chối; gia sư có thể chỉnh sửa và gửi duyệt lại.";
        return RedirectToAction(nameof(Profiles));
    }

    [HttpGet]
    [RequirePermission(PermissionCodes.CatalogsManage)]
    public async Task<IActionResult> Catalogs()
    {
        return View(await BuildCatalogsViewModelAsync());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequirePermission(PermissionCodes.CatalogsManage)]
    public async Task<IActionResult> AddClass(string name)
    {
        var normalizedName = name?.Trim();
        if (string.IsNullOrWhiteSpace(normalizedName) || normalizedName.Length > 100)
        {
            TempData["ErrorMessage"] = "Tên lớp là bắt buộc và không được quá 100 ký tự.";
            return RedirectToAction(nameof(Catalogs));
        }

        if (await _dbContext.LopHocs.AnyAsync(item => item.TenLop == normalizedName))
        {
            TempData["ErrorMessage"] = "Tên lớp này đã tồn tại.";
            return RedirectToAction(nameof(Catalogs));
        }

        _dbContext.LopHocs.Add(new LopHoc { TenLop = normalizedName });
        await _dbContext.SaveChangesAsync();
        TempData["StatusMessage"] = "Đã thêm lớp học.";
        return RedirectToAction(nameof(Catalogs));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequirePermission(PermissionCodes.CatalogsManage)]
    public async Task<IActionResult> DeleteClass(int id)
    {
        var classItem = await _dbContext.LopHocs.FindAsync(id);
        if (classItem is null)
        {
            return NotFound();
        }

        var isInUse = await _dbContext.HoSoLopHocs.AnyAsync(item => item.MaLopHoc == id) ||
            await _dbContext.DangKyHocs.AnyAsync(item => item.MaLopHoc == id);
        if (isInUse)
        {
            TempData["ErrorMessage"] = "Không thể xóa lớp đang được hồ sơ hoặc yêu cầu đăng ký sử dụng.";
            return RedirectToAction(nameof(Catalogs));
        }

        _dbContext.LopHocs.Remove(classItem);
        await _dbContext.SaveChangesAsync();
        TempData["StatusMessage"] = "Đã xóa lớp học.";
        return RedirectToAction(nameof(Catalogs));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequirePermission(PermissionCodes.CatalogsManage)]
    public async Task<IActionResult> AddTeachingMethod(string name)
    {
        var normalizedName = name?.Trim();
        if (string.IsNullOrWhiteSpace(normalizedName) || normalizedName.Length > 100)
        {
            TempData["ErrorMessage"] = "Tên hình thức là bắt buộc và không được quá 100 ký tự.";
            return RedirectToAction(nameof(Catalogs));
        }

        if (await _dbContext.HinhThucGiangDays.AnyAsync(item => item.TenHinhThuc == normalizedName))
        {
            TempData["ErrorMessage"] = "Hình thức này đã tồn tại.";
            return RedirectToAction(nameof(Catalogs));
        }

        _dbContext.HinhThucGiangDays.Add(new HinhThucGiangDay { TenHinhThuc = normalizedName });
        await _dbContext.SaveChangesAsync();
        TempData["StatusMessage"] = "Đã thêm hình thức giảng dạy.";
        return RedirectToAction(nameof(Catalogs));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequirePermission(PermissionCodes.CatalogsManage)]
    public async Task<IActionResult> DeleteTeachingMethod(int id)
    {
        var method = await _dbContext.HinhThucGiangDays.FindAsync(id);
        if (method is null)
        {
            return NotFound();
        }

        if (await _dbContext.HoSoHinhThucs.AnyAsync(item => item.MaHinhThuc == id))
        {
            TempData["ErrorMessage"] = "Không thể xóa hình thức đang được hồ sơ sử dụng.";
            return RedirectToAction(nameof(Catalogs));
        }

        _dbContext.HinhThucGiangDays.Remove(method);
        await _dbContext.SaveChangesAsync();
        TempData["StatusMessage"] = "Đã xóa hình thức giảng dạy.";
        return RedirectToAction(nameof(Catalogs));
    }

    [HttpGet]
    [RequirePermission(PermissionCodes.EnrollmentsManage)]
    public async Task<IActionResult> Enrollments()
    {
        return View(new AdminEnrollmentsViewModel
        {
            Requests = await _dbContext.DangKyHocs
                .AsNoTracking()
                .Include(item => item.HoSoCaNhan)
                .Include(item => item.LopHoc)
                .OrderByDescending(item => item.NgayDangKy)
                .ToListAsync()
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequirePermission(PermissionCodes.EnrollmentsManage)]
    public async Task<IActionResult> UpdateEnrollmentStatus(int id, string status)
    {
        if (status is not ("ChoXacNhan" or "DaXacNhan" or "TuChoi"))
        {
            return BadRequest("Trạng thái yêu cầu không hợp lệ.");
        }

        var request = await _dbContext.DangKyHocs.FindAsync(id);
        if (request is null)
        {
            return NotFound();
        }

        request.TrangThai = status;
        await _dbContext.SaveChangesAsync();
        TempData["StatusMessage"] = "Đã cập nhật trạng thái yêu cầu đăng ký.";
        return RedirectToAction(nameof(Enrollments));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequirePermission(PermissionCodes.AccountsManage)]
    public async Task<IActionResult> AssignRoles(int id, int[]? roleIds)
    {
        var currentAccountId = GetAccountId();
        if (id == currentAccountId)
        {
            TempData["ErrorMessage"] = "Không thể thay đổi vai trò của chính tài khoản đang đăng nhập.";
            return RedirectToAction(nameof(Accounts));
        }

        var account = await _dbContext.TaiKhoans
            .Include(item => item.AccountRoles)
            .SingleOrDefaultAsync(item => item.MaTaiKhoan == id);
        if (account is null)
        {
            return NotFound();
        }

        var selectedRoleIds = (roleIds ?? []).Distinct().ToArray();
        var selectedRoles = await _dbContext.AccessRoles
            .Where(item => selectedRoleIds.Contains(item.MaVaiTro))
            .ToListAsync();
        if (selectedRoles.Count != selectedRoleIds.Length)
        {
            return BadRequest("Một hoặc nhiều vai trò không hợp lệ.");
        }

        await using var transaction = await _dbContext.Database.BeginTransactionAsync();
        _dbContext.AccountRoles.RemoveRange(account.AccountRoles);
        foreach (var role in selectedRoles)
        {
            _dbContext.AccountRoles.Add(new AccountRole
            {
                MaTaiKhoan = account.MaTaiKhoan,
                MaVaiTro = role.MaVaiTro
            });
        }

        await _dbContext.SaveChangesAsync();
        if (!await HasActiveRoleManagerAsync())
        {
            await transaction.RollbackAsync();
            TempData["ErrorMessage"] = "Không thể gỡ quyền quản lý vai trò cuối cùng đang hoạt động.";
            return RedirectToAction(nameof(Accounts));
        }

        await transaction.CommitAsync();
        TempData["StatusMessage"] = $"Đã cập nhật vai trò cho tài khoản {account.TenDangNhap}.";
        return RedirectToAction(nameof(Accounts));
    }

    private async Task<AdminCatalogsViewModel> BuildCatalogsViewModelAsync()
    {
        return new AdminCatalogsViewModel
        {
            Classes = await _dbContext.LopHocs
                .AsNoTracking()
                .OrderBy(item => item.TenLop)
                .ToListAsync(),
            TeachingMethods = await _dbContext.HinhThucGiangDays
                .AsNoTracking()
                .OrderBy(item => item.TenHinhThuc)
                .ToListAsync()
        };
    }

    private int GetAccountId()
    {
        return int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var accountId)
            ? accountId
            : 0;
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
