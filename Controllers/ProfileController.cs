using System.Globalization;
using System.Security.Claims;
using HeThongGiaSuToan.Web.Data;
using HeThongGiaSuToan.Web.Models;
using HeThongGiaSuToan.Web.Services;
using HeThongGiaSuToan.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HeThongGiaSuToan.Web.Controllers;

public class ProfileController : Controller
{
    private readonly ApplicationDbContext _dbContext;
    private readonly ProfileImageService _imageService;

    public ProfileController(
        ApplicationDbContext dbContext,
        IWebHostEnvironment environment)
    {
        _dbContext = dbContext;
        _imageService = new ProfileImageService(environment);
    }

    [HttpGet]
    [Authorize(Roles = "GiaoVien,GiaSu")]
    public async Task<IActionResult> Index()
    {
        if (!TryGetAccountId(out var accountId))
        {
            return Forbid();
        }

        var profile = await _dbContext.HoSoCaNhans
            .AsNoTracking()
            .Where(item => item.MaTaiKhoan == accountId)
            .Include(item => item.ThongTinChuyenMon)
            .Include(item => item.HoSoLopHocs)
                .ThenInclude(profileClass => profileClass.LopHoc)
            .Include(item => item.HoSoHinhThucs)
                .ThenInclude(profileMethod => profileMethod.HinhThucGiangDay)
            .SingleOrDefaultAsync();

        return View(new ProfileOverviewViewModel { HoSo = profile });
    }

    [HttpGet]
    [Authorize(Roles = "GiaoVien,GiaSu")]
    public async Task<IActionResult> Edit()
    {
        if (!TryGetAccountId(out var accountId))
        {
            return Forbid();
        }

        var profile = await _dbContext.HoSoCaNhans
            .AsNoTracking()
            .SingleOrDefaultAsync(item => item.MaTaiKhoan == accountId);

        return View(profile is null
            ? new ProfileEditViewModel()
            : ToEditViewModel(profile));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "GiaoVien,GiaSu")]
    public async Task<IActionResult> Edit(ProfileEditViewModel model)
    {
        if (!TryGetAccountId(out var accountId))
        {
            return Forbid();
        }

        if (model.NgaySinh > DateTime.Today)
        {
            ModelState.AddModelError(nameof(model.NgaySinh), "Ngày sinh không thể ở tương lai.");
        }

        if (!ModelState.IsValid)
        {
            await SetCurrentAvatarAsync(model, accountId);
            return View(model);
        }

        var profile = await _dbContext.HoSoCaNhans
            .SingleOrDefaultAsync(item => item.MaTaiKhoan == accountId);
        var isNewProfile = profile is null;
        profile ??= new HoSoCaNhan
        {
            MaTaiKhoan = accountId,
            NgayTao = DateTimeOffset.UtcNow.ToString("O", CultureInfo.InvariantCulture)
        };

        string? newAvatarPath = null;
        if (model.AnhDaiDien is not null)
        {
            try
            {
                newAvatarPath = await _imageService.SaveAvatarAsync(model.AnhDaiDien, HttpContext.RequestAborted);
            }
            catch (InvalidDataException exception)
            {
                ModelState.AddModelError(nameof(model.AnhDaiDien), exception.Message);
                model.AnhDaiDienHienTai = profile.AnhDaiDien;
                return View(model);
            }
            catch (IOException)
            {
                ModelState.AddModelError(nameof(model.AnhDaiDien), "Không thể lưu ảnh lúc này. Vui lòng thử lại.");
                model.AnhDaiDienHienTai = profile.AnhDaiDien;
                return View(model);
            }
            catch (UnauthorizedAccessException)
            {
                ModelState.AddModelError(nameof(model.AnhDaiDien), "Không thể lưu ảnh lúc này. Vui lòng thử lại.");
                model.AnhDaiDienHienTai = profile.AnhDaiDien;
                return View(model);
            }
        }

        profile.HoTen = model.HoTen.Trim();
        profile.NgaySinh = model.NgaySinh?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        profile.GioiTinh = NormalizeOptional(model.GioiTinh);
        profile.DiaChi = NormalizeOptional(model.DiaChi);
        profile.KhuVuc = model.KhuVuc.Trim();
        profile.MoTaBanThan = NormalizeOptional(model.MoTaBanThan);
        profile.AnhDaiDien = newAvatarPath ?? profile.AnhDaiDien;
        profile.TrangThaiDuyet = "ChoDuyet";

        if (isNewProfile)
        {
            _dbContext.HoSoCaNhans.Add(profile);
        }

        try
        {
            await _dbContext.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            _imageService.DeleteAvatar(newAvatarPath);
            throw;
        }

        TempData["StatusMessage"] = isNewProfile
            ? "Hồ sơ đã được tạo và đang chờ quản lý duyệt."
            : "Hồ sơ đã được cập nhật và chuyển về trạng thái chờ duyệt.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    [Authorize(Roles = "GiaoVien,GiaSu")]
    public async Task<IActionResult> Expertise()
    {
        if (!TryGetAccountId(out var accountId))
        {
            return Forbid();
        }

        var profile = await _dbContext.HoSoCaNhans
            .AsNoTracking()
            .Include(item => item.ThongTinChuyenMon)
            .SingleOrDefaultAsync(item => item.MaTaiKhoan == accountId);
        if (profile is null)
        {
            TempData["ErrorMessage"] = "Hãy tạo hồ sơ cá nhân trước khi cập nhật chuyên môn.";
            return RedirectToAction(nameof(Edit));
        }

        var expertise = profile.ThongTinChuyenMon;
        return View(expertise is null
            ? new ExpertiseEditViewModel()
            : new ExpertiseEditViewModel
            {
                TrinhDo = expertise.TrinhDo,
                ChuyenNganh = expertise.ChuyenNganh,
                BangCap = expertise.BangCap,
                KinhNghiemGiangDay = expertise.KinhNghiemGiangDay,
                DoiTuongGiangDay = expertise.DoiTuongGiangDay,
                HocPhi = expertise.HocPhi,
                DonViHocPhi = expertise.DonViHocPhi,
                MoTaChuyenMon = expertise.MoTaChuyenMon
            });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "GiaoVien,GiaSu")]
    public async Task<IActionResult> Expertise(ExpertiseEditViewModel model)
    {
        if (!TryGetAccountId(out var accountId))
        {
            return Forbid();
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var profile = await _dbContext.HoSoCaNhans
            .Include(item => item.ThongTinChuyenMon)
            .SingleOrDefaultAsync(item => item.MaTaiKhoan == accountId);
        if (profile is null)
        {
            TempData["ErrorMessage"] = "Hãy tạo hồ sơ cá nhân trước khi cập nhật chuyên môn.";
            return RedirectToAction(nameof(Edit));
        }

        var expertise = profile.ThongTinChuyenMon;
        if (expertise is null)
        {
            expertise = new ThongTinChuyenMon { MaHoSo = profile.MaHoSo };
            _dbContext.ThongTinChuyenMons.Add(expertise);
            profile.ThongTinChuyenMon = expertise;
        }

        expertise.TrinhDo = model.TrinhDo.Trim();
        expertise.ChuyenNganh = NormalizeOptional(model.ChuyenNganh);
        expertise.BangCap = NormalizeOptional(model.BangCap);
        expertise.KinhNghiemGiangDay = NormalizeOptional(model.KinhNghiemGiangDay);
        expertise.DoiTuongGiangDay = NormalizeOptional(model.DoiTuongGiangDay);
        expertise.HocPhi = model.HocPhi;
        expertise.DonViHocPhi = model.DonViHocPhi.Trim();
        expertise.MoTaChuyenMon = NormalizeOptional(model.MoTaChuyenMon);
        profile.TrangThaiDuyet = "ChoDuyet";

        await _dbContext.SaveChangesAsync();
        TempData["StatusMessage"] = "Thông tin chuyên môn đã lưu và hồ sơ đang chờ duyệt.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    [Authorize(Roles = "GiaoVien,GiaSu")]
    public async Task<IActionResult> TeachingOptions()
    {
        if (!TryGetAccountId(out var accountId))
        {
            return Forbid();
        }

        var profile = await _dbContext.HoSoCaNhans
            .AsNoTracking()
            .Include(item => item.HoSoLopHocs)
            .Include(item => item.HoSoHinhThucs)
            .SingleOrDefaultAsync(item => item.MaTaiKhoan == accountId);
        if (profile is null)
        {
            TempData["ErrorMessage"] = "Hãy tạo hồ sơ cá nhân trước khi chọn lớp và hình thức dạy.";
            return RedirectToAction(nameof(Edit));
        }

        return View(await BuildTeachingOptionsViewModelAsync(
            profile.HoSoLopHocs.Select(item => item.MaLopHoc),
            profile.HoSoHinhThucs.Select(item => item.MaHinhThuc)));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "GiaoVien,GiaSu")]
    public async Task<IActionResult> TeachingOptions(ProfileTeachingOptionsViewModel model)
    {
        if (!TryGetAccountId(out var accountId))
        {
            return Forbid();
        }

        var selectedClassIds = model.SelectedClassIds.Distinct().ToList();
        var selectedTeachingMethodIds = model.SelectedTeachingMethodIds.Distinct().ToList();
        var validClassIds = await _dbContext.LopHocs
            .Where(item => selectedClassIds.Contains(item.MaLopHoc))
            .Select(item => item.MaLopHoc)
            .ToListAsync();
        var validTeachingMethodIds = await _dbContext.HinhThucGiangDays
            .Where(item => selectedTeachingMethodIds.Contains(item.MaHinhThuc))
            .Select(item => item.MaHinhThuc)
            .ToListAsync();

        if (validClassIds.Count != selectedClassIds.Count)
        {
            ModelState.AddModelError(nameof(model.SelectedClassIds), "Danh sách lớp học không hợp lệ.");
        }

        if (validTeachingMethodIds.Count != selectedTeachingMethodIds.Count)
        {
            ModelState.AddModelError(nameof(model.SelectedTeachingMethodIds), "Hình thức giảng dạy không hợp lệ.");
        }

        if (!ModelState.IsValid)
        {
            model = await BuildTeachingOptionsViewModelAsync(selectedClassIds, selectedTeachingMethodIds);
            ModelState.AddModelError(string.Empty, "Vui lòng kiểm tra lại các lựa chọn.");
            return View(model);
        }

        var profile = await _dbContext.HoSoCaNhans
            .Include(item => item.HoSoLopHocs)
            .Include(item => item.HoSoHinhThucs)
            .SingleOrDefaultAsync(item => item.MaTaiKhoan == accountId);
        if (profile is null)
        {
            TempData["ErrorMessage"] = "Hãy tạo hồ sơ cá nhân trước khi chọn lớp và hình thức dạy.";
            return RedirectToAction(nameof(Edit));
        }

        profile.HoSoLopHocs.Clear();
        foreach (var classId in selectedClassIds)
        {
            profile.HoSoLopHocs.Add(new HoSoLopHoc
            {
                MaHoSo = profile.MaHoSo,
                MaLopHoc = classId
            });
        }

        profile.HoSoHinhThucs.Clear();
        foreach (var teachingMethodId in selectedTeachingMethodIds)
        {
            profile.HoSoHinhThucs.Add(new HoSoHinhThuc
            {
                MaHoSo = profile.MaHoSo,
                MaHinhThuc = teachingMethodId
            });
        }

        profile.TrangThaiDuyet = "ChoDuyet";
        await _dbContext.SaveChangesAsync();
        TempData["StatusMessage"] = "Lựa chọn lớp và hình thức dạy đã lưu; hồ sơ đang chờ duyệt.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult Avatar(string? fileName)
    {
        var path = _imageService.GetAvatarPath(fileName);
        if (path is null)
        {
            return NotFound();
        }

        var contentType = Path.GetExtension(path).ToLowerInvariant() switch
        {
            ".jpg" => "image/jpeg",
            ".png" => "image/png",
            ".webp" => "image/webp",
            _ => "application/octet-stream"
        };
        return PhysicalFile(path, contentType);
    }

    private async Task<ProfileTeachingOptionsViewModel> BuildTeachingOptionsViewModelAsync(
        IEnumerable<int> selectedClassIds,
        IEnumerable<int> selectedTeachingMethodIds)
    {
        var selectedClasses = selectedClassIds.ToHashSet();
        var selectedMethods = selectedTeachingMethodIds.ToHashSet();
        var classes = await _dbContext.LopHocs
            .AsNoTracking()
            .OrderBy(item => item.TenLop)
            .Select(item => new ProfileOptionViewModel
            {
                Id = item.MaLopHoc,
                Name = item.TenLop,
                IsSelected = selectedClasses.Contains(item.MaLopHoc)
            })
            .ToListAsync();
        var methods = await _dbContext.HinhThucGiangDays
            .AsNoTracking()
            .OrderBy(item => item.TenHinhThuc)
            .Select(item => new ProfileOptionViewModel
            {
                Id = item.MaHinhThuc,
                Name = item.TenHinhThuc,
                IsSelected = selectedMethods.Contains(item.MaHinhThuc)
            })
            .ToListAsync();

        return new ProfileTeachingOptionsViewModel
        {
            Classes = classes,
            TeachingMethods = methods,
            SelectedClassIds = selectedClasses.ToList(),
            SelectedTeachingMethodIds = selectedMethods.ToList()
        };
    }

    private async Task SetCurrentAvatarAsync(ProfileEditViewModel model, int accountId)
    {
        model.AnhDaiDienHienTai = await _dbContext.HoSoCaNhans
            .AsNoTracking()
            .Where(item => item.MaTaiKhoan == accountId)
            .Select(item => item.AnhDaiDien)
            .SingleOrDefaultAsync();
    }

    private static ProfileEditViewModel ToEditViewModel(HoSoCaNhan profile)
    {
        DateTime? birthDate = null;
        if (DateTime.TryParseExact(
                profile.NgaySinh,
                "yyyy-MM-dd",
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out var parsedBirthDate))
        {
            birthDate = parsedBirthDate;
        }

        return new ProfileEditViewModel
        {
            HoTen = profile.HoTen,
            NgaySinh = birthDate,
            GioiTinh = profile.GioiTinh,
            DiaChi = profile.DiaChi,
            KhuVuc = profile.KhuVuc,
            MoTaBanThan = profile.MoTaBanThan,
            AnhDaiDienHienTai = profile.AnhDaiDien
        };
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
