namespace HeThongGiaSuToan.Web.Models;

public class RolePermission
{
    public int MaVaiTro { get; set; }
    public int MaQuyen { get; set; }
    public AccessRole AccessRole { get; set; } = null!;
    public Permission Permission { get; set; } = null!;
}
