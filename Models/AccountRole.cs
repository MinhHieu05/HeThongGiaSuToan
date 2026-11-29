namespace HeThongGiaSuToan.Web.Models;

public class AccountRole
{
    public int MaTaiKhoan { get; set; }
    public int MaVaiTro { get; set; }
    public TaiKhoan TaiKhoan { get; set; } = null!;
    public AccessRole AccessRole { get; set; } = null!;
}
