namespace HeThongGiaSuToan.Web.Models;

public class HinhThucGiangDay
{
    public int MaHinhThuc { get; set; }
    public string TenHinhThuc { get; set; } = string.Empty;

    public ICollection<HoSoHinhThuc> HoSoHinhThucs { get; set; } = new List<HoSoHinhThuc>();
}
