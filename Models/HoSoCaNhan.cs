namespace HeThongGiaSuToan.Web.Models;

public class HoSoCaNhan
{
    public int MaHoSo { get; set; }
    public int MaTaiKhoan { get; set; }
    public string HoTen { get; set; } = string.Empty;
    public string? NgaySinh { get; set; }
    public string? GioiTinh { get; set; }
    public string? DiaChi { get; set; }
    public string KhuVuc { get; set; } = string.Empty;
    public string? AnhDaiDien { get; set; }
    public string? MoTaBanThan { get; set; }
    public string TrangThaiDuyet { get; set; } = string.Empty;
    public string NgayTao { get; set; } = string.Empty;

    public TaiKhoan TaiKhoan { get; set; } = null!;
    public ThongTinChuyenMon? ThongTinChuyenMon { get; set; }
    public ICollection<HoSoLopHoc> HoSoLopHocs { get; set; } = new List<HoSoLopHoc>();
    public ICollection<HoSoHinhThuc> HoSoHinhThucs { get; set; } = new List<HoSoHinhThuc>();
    public ICollection<DangKyHoc> DangKyHocs { get; set; } = new List<DangKyHoc>();
}
