namespace HeThongGiaSuToan.Web.Models;

public class DangKyHoc
{
    public int MaDangKy { get; set; }
    public int MaHoSo { get; set; }
    public int MaLopHoc { get; set; }
    public string HoTenHocVien { get; set; } = string.Empty;
    public string SoDienThoai { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string? NoiDungDangKy { get; set; }
    public string NgayDangKy { get; set; } = string.Empty;
    public string TrangThai { get; set; } = string.Empty;

    public HoSoCaNhan HoSoCaNhan { get; set; } = null!;
    public LopHoc LopHoc { get; set; } = null!;
}
