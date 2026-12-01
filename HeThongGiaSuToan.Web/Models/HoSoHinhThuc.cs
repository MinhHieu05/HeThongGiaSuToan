namespace HeThongGiaSuToan.Web.Models;

public class HoSoHinhThuc
{
    public int MaHoSo { get; set; }
    public int MaHinhThuc { get; set; }

    public HoSoCaNhan HoSoCaNhan { get; set; } = null!;
    public HinhThucGiangDay HinhThucGiangDay { get; set; } = null!;
}
