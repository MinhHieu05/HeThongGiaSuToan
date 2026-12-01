namespace HeThongGiaSuToan.Web.Models;

public class AccessRole
{
    public int MaVaiTro { get; set; }
    public string TenVaiTro { get; set; } = string.Empty;
    public string MoTa { get; set; } = string.Empty;
    public bool LaHeThong { get; set; }
    public ICollection<AccountRole> AccountRoles { get; set; } = new List<AccountRole>();
    public ICollection<RolePermission> RolePermissions { get; set; } = new List<RolePermission>();
}
