namespace HeThongGiaSuToan.Web.Models;

public class TaiKhoan
{
    public int MaTaiKhoan { get; set; }
    public string TenDangNhap { get; set; } = string.Empty;
    public string MatKhau { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? SoDienThoai { get; set; }
    public string VaiTro { get; set; } = string.Empty;
    public string TrangThai { get; set; } = string.Empty;
    public string NgayTao { get; set; } = string.Empty;

    public HoSoCaNhan? HoSoCaNhan { get; set; }
    public ICollection<MaXacThuc> MaXacThucs { get; set; } = new List<MaXacThuc>();
    public ICollection<AccountRole> AccountRoles { get; set; } = new List<AccountRole>();
}
