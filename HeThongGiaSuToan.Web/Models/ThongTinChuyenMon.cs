namespace HeThongGiaSuToan.Web.Models;

public class ThongTinChuyenMon
{
    public int MaChuyenMon { get; set; }
    public int MaHoSo { get; set; }
    public string TrinhDo { get; set; } = string.Empty;
    public string? ChuyenNganh { get; set; }
    public string? BangCap { get; set; }
    public string? KinhNghiemGiangDay { get; set; }
    public string? DoiTuongGiangDay { get; set; }
    public int HocPhi { get; set; }
    public string DonViHocPhi { get; set; } = string.Empty;
    public string? MoTaChuyenMon { get; set; }

    public HoSoCaNhan HoSoCaNhan { get; set; } = null!;
}
