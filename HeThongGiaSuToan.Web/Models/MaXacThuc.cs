namespace HeThongGiaSuToan.Web.Models;

public class MaXacThuc
{
    public int MaXacThucId { get; set; }
    public int MaTaiKhoan { get; set; }
    public string MaOTPHash { get; set; } = string.Empty;
    public string MucDich { get; set; } = string.Empty;
    public string ThoiGianTao { get; set; } = string.Empty;
    public string ThoiGianHetHan { get; set; } = string.Empty;
    public string TrangThai { get; set; } = string.Empty;

    public TaiKhoan TaiKhoan { get; set; } = null!;
}
