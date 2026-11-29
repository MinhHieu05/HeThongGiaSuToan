using HeThongGiaSuToan.Web.Data;
using HeThongGiaSuToan.Web.Models;
using HeThongGiaSuToan.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HeThongGiaSuToan.Web.Controllers;

public class SearchController : Controller
{
    private readonly ApplicationDbContext _dbContext;

    public SearchController(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IActionResult> Index(
        string? q,
        string? khuVuc,
        string? trinhDo,
        int? maLopHoc,
        int? maHinhThuc,
        int? hocPhiToiDa,
        int page = 1)
    {
        if (hocPhiToiDa < 0)
        {
            return BadRequest("Mức học phí tối đa không hợp lệ.");
        }

        const int pageSize = 6;
        var searchTerm = q?.Trim();
        var selectedArea = khuVuc?.Trim();
        var selectedEducationLevel = trinhDo?.Trim();
        var profilesQuery = _dbContext.HoSoCaNhans
            .AsNoTracking()
            .Where(profile =>
                profile.TrangThaiDuyet == "DaDuyet" &&
                profile.TaiKhoan.TrangThai == "HoatDong");

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            profilesQuery = profilesQuery.Where(profile =>
                profile.HoTen.Contains(searchTerm) ||
                profile.KhuVuc.Contains(searchTerm));
        }

        if (!string.IsNullOrWhiteSpace(selectedArea))
        {
            profilesQuery = profilesQuery.Where(profile => profile.KhuVuc == selectedArea);
        }

        if (!string.IsNullOrWhiteSpace(selectedEducationLevel))
        {
            profilesQuery = profilesQuery.Where(profile =>
                profile.ThongTinChuyenMon != null &&
                profile.ThongTinChuyenMon.TrinhDo == selectedEducationLevel);
        }

        if (maLopHoc.HasValue)
        {
            profilesQuery = profilesQuery.Where(profile =>
                profile.HoSoLopHocs.Any(profileClass => profileClass.MaLopHoc == maLopHoc));
        }

        if (maHinhThuc.HasValue)
        {
            profilesQuery = profilesQuery.Where(profile =>
                profile.HoSoHinhThucs.Any(teachingMethod =>
                    teachingMethod.MaHinhThuc == maHinhThuc));
        }

        if (hocPhiToiDa.HasValue)
        {
            profilesQuery = profilesQuery.Where(profile =>
                profile.ThongTinChuyenMon != null &&
                profile.ThongTinChuyenMon.HocPhi <= hocPhiToiDa);
        }

        var totalResults = await profilesQuery.CountAsync();
        var totalPages = (int)Math.Ceiling(totalResults / (double)pageSize);
        var currentPage = Math.Clamp(page, 1, Math.Max(totalPages, 1));
        var profiles = await profilesQuery
            .Include(profile => profile.ThongTinChuyenMon)
            .OrderBy(profile => profile.HoTen)
            .Skip((currentPage - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        var areas = await _dbContext.HoSoCaNhans
            .AsNoTracking()
            .Where(profile =>
                profile.TrangThaiDuyet == "DaDuyet" &&
                profile.TaiKhoan.TrangThai == "HoatDong")
            .Select(profile => profile.KhuVuc)
            .Distinct()
            .OrderBy(area => area)
            .ToListAsync();

        var educationLevels = await _dbContext.ThongTinChuyenMons
            .AsNoTracking()
            .Where(expertise =>
                expertise.HoSoCaNhan.TrangThaiDuyet == "DaDuyet" &&
                expertise.HoSoCaNhan.TaiKhoan.TrangThai == "HoatDong")
            .Select(expertise => expertise.TrinhDo)
            .Distinct()
            .OrderBy(level => level)
            .ToListAsync();

        var classes = await _dbContext.LopHocs
            .AsNoTracking()
            .OrderBy(classItem => classItem.TenLop)
            .ToListAsync();

        var teachingMethods = await _dbContext.HinhThucGiangDays
            .AsNoTracking()
            .OrderBy(method => method.TenHinhThuc)
            .ToListAsync();

        return View(new TutorSearchViewModel
        {
            Profiles = profiles,
            Areas = areas,
            EducationLevels = educationLevels,
            Classes = classes,
            TeachingMethods = teachingMethods,
            Query = searchTerm,
            Area = selectedArea,
            EducationLevel = selectedEducationLevel,
            ClassId = maLopHoc,
            TeachingMethodId = maHinhThuc,
            MaximumFee = hocPhiToiDa,
            TotalResults = totalResults,
            Page = currentPage,
            PageSize = pageSize,
            TotalPages = totalPages
        });
    }

    public async Task<IActionResult> Details(int id)
    {
        var profile = await _dbContext.HoSoCaNhans
            .AsNoTracking()
            .Where(profile =>
                profile.MaHoSo == id &&
                profile.TrangThaiDuyet == "DaDuyet" &&
                profile.TaiKhoan.TrangThai == "HoatDong")
            .Include(profile => profile.ThongTinChuyenMon)
            .Include(profile => profile.HoSoLopHocs)
                .ThenInclude(profileClass => profileClass.LopHoc)
            .Include(profile => profile.HoSoHinhThucs)
                .ThenInclude(profileTeachingMethod => profileTeachingMethod.HinhThucGiangDay)
            .SingleOrDefaultAsync();

        return profile is null ? NotFound() : View(profile);
    }
}
