using System.Diagnostics;
using HeThongGiaSuToan.Web.Data;
using Microsoft.AspNetCore.Mvc;
using HeThongGiaSuToan.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace HeThongGiaSuToan.Web.Controllers;

public class HomeController : Controller
{
    private readonly ApplicationDbContext _dbContext;

    public HomeController(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public IActionResult Index()
    {
        var profiles = _dbContext.HoSoCaNhans
            .AsNoTracking()
            .Where(profile =>
                profile.TrangThaiDuyet == "DaDuyet" &&
                profile.TaiKhoan.TrangThai == "HoatDong")
            .Include(profile => profile.ThongTinChuyenMon)
            .OrderBy(profile => profile.HoTen)
            .Take(3)
            .ToList();

        return View(profiles);
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
