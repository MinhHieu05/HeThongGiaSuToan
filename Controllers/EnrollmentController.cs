using System.Globalization;
using System.Security.Claims;
using HeThongGiaSuToan.Web.Data;
using HeThongGiaSuToan.Web.Models;
using HeThongGiaSuToan.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

namespace HeThongGiaSuToan.Web.Controllers;

public class EnrollmentController : Controller
{
    private const string PendingStatus = "ChoXacNhan";
    private const string ConfirmedStatus = "DaXacNhan";
    private const string RejectedStatus = "TuChoi";

    private readonly ApplicationDbContext _dbContext;

    public EnrollmentController(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    [HttpGet]
    public async Task<IActionResult> Create(int profileId)
    {
        var profile = await GetApprovedProfileAsync(profileId);
        if (profile is null)
        {
            return NotFound();
        }

        return View(await CreateViewModelAsync(profile, new EnrollmentCreateViewModel()));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [EnableRateLimiting("enrollment")]
    public async Task<IActionResult> Create(EnrollmentCreateViewModel model)
    {
        var profile = await GetApprovedProfileAsync(model.MaHoSo);
        if (profile is null)
        {
            return NotFound();
        }

        var classIsOffered = profile.HoSoLopHocs.Any(item => item.MaLopHoc == model.MaLopHoc);
        if (!classIsOffered)
        {
            ModelState.AddModelError(nameof(model.MaLopHoc), "Gia sư không nhận dạy lớp đã chọn.");
        }

        if (!ModelState.IsValid)
        {
            return View(await CreateViewModelAsync(profile, model));
        }

        _dbContext.DangKyHocs.Add(new DangKyHoc
        {
            MaHoSo = profile.MaHoSo,
            MaLopHoc = model.MaLopHoc,
            HoTenHocVien = model.HoTenHocVien.Trim(),
            SoDienThoai = model.SoDienThoai.Trim(),
            Email = NormalizeOptional(model.Email),
            NoiDungDangKy = NormalizeOptional(model.NoiDungDangKy),
            NgayDangKy = DateTimeOffset.UtcNow.ToString("O", CultureInfo.InvariantCulture),
            TrangThai = PendingStatus
        });
        await _dbContext.SaveChangesAsync();

        TempData["StatusMessage"] = "Yêu cầu đăng ký đã được gửi đến gia sư.";
        return RedirectToAction(nameof(SearchController.Details), "Search", new { id = profile.MaHoSo });
    }

    [HttpGet]
    [Authorize(Roles = "GiaoVien,GiaSu")]
    public async Task<IActionResult> MyRequests()
    {
        if (!TryGetAccountId(out var accountId))
        {
            return Forbid();
        }

        var requests = await _dbContext.DangKyHocs
            .AsNoTracking()
            .Where(item => item.HoSoCaNhan.MaTaiKhoan == accountId)
            .Include(item => item.HoSoCaNhan)
            .Include(item => item.LopHoc)
            .OrderByDescending(item => item.NgayDangKy)
            .ToListAsync();

        return View(new EnrollmentListViewModel { Requests = requests });
    }

    [HttpPost]
    [Authorize(Roles = "GiaoVien,GiaSu")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateRequestStatus(int id, string status)
    {
        if (!TryGetAccountId(out var accountId))
        {
            return Forbid();
        }

        if (status is not (ConfirmedStatus or RejectedStatus))
        {
            return BadRequest("Trạng thái yêu cầu không hợp lệ.");
        }

        var request = await _dbContext.DangKyHocs
            .Include(item => item.HoSoCaNhan)
            .SingleOrDefaultAsync(item =>
                item.MaDangKy == id &&
                item.HoSoCaNhan.MaTaiKhoan == accountId);
        if (request is null)
        {
            return NotFound();
        }

        if (request.TrangThai != PendingStatus)
        {
            TempData["ErrorMessage"] = "Chỉ có thể cập nhật yêu cầu đang chờ xác nhận.";
            return RedirectToAction(nameof(MyRequests));
        }

        request.TrangThai = status;
        await _dbContext.SaveChangesAsync();
        TempData["StatusMessage"] = status == ConfirmedStatus
            ? "Đã xác nhận yêu cầu đăng ký."
            : "Đã từ chối yêu cầu đăng ký.";
        return RedirectToAction(nameof(MyRequests));
    }

    private async Task<HoSoCaNhan?> GetApprovedProfileAsync(int profileId)
    {
        return await _dbContext.HoSoCaNhans
            .AsNoTracking()
            .Where(item =>
                item.MaHoSo == profileId &&
                item.TrangThaiDuyet == "DaDuyet" &&
                item.TaiKhoan.TrangThai == "HoatDong")
            .Include(item => item.HoSoLopHocs)
            .SingleOrDefaultAsync();
    }

    private async Task<EnrollmentCreateViewModel> CreateViewModelAsync(
        HoSoCaNhan profile,
        EnrollmentCreateViewModel model)
    {
        model.MaHoSo = profile.MaHoSo;
        model.HoTenGiaSu = profile.HoTen;
        var offeredClassIds = profile.HoSoLopHocs
            .Select(item => item.MaLopHoc)
            .ToArray();
        model.LopHocs = await _dbContext.LopHocs
            .AsNoTracking()
            .Where(classItem => offeredClassIds.Contains(classItem.MaLopHoc))
            .OrderBy(classItem => classItem.TenLop)
            .Select(classItem => new SelectListItem
            {
                Value = classItem.MaLopHoc.ToString(CultureInfo.InvariantCulture),
                Text = classItem.TenLop,
                Selected = classItem.MaLopHoc == model.MaLopHoc
            })
            .ToListAsync();
        return model;
    }

    private bool TryGetAccountId(out int accountId)
    {
        return int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out accountId);
    }

    private static string? NormalizeOptional(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }
}
