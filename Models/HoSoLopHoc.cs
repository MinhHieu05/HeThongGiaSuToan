namespace HeThongGiaSuToan.Web.Models;

public class HoSoLopHoc
{
    public int MaHoSo { get; set; }
    public int MaLopHoc { get; set; }

    public HoSoCaNhan HoSoCaNhan { get; set; } = null!;
    public LopHoc LopHoc { get; set; } = null!;
}
