namespace HeThongGiaSuToan.Web.Models;

public class LopHoc
{
    public int MaLopHoc { get; set; }
    public string TenLop { get; set; } = string.Empty;

    public ICollection<HoSoLopHoc> HoSoLopHocs { get; set; } = new List<HoSoLopHoc>();
    public ICollection<DangKyHoc> DangKyHocs { get; set; } = new List<DangKyHoc>();
}
