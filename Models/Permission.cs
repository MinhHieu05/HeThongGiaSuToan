namespace HeThongGiaSuToan.Web.Models;

public class Permission
{
    public int MaQuyen { get; set; }
    public string MaQuyenCode { get; set; } = string.Empty;
    public string TenQuyen { get; set; } = string.Empty;
    public string MoTa { get; set; } = string.Empty;
    public ICollection<RolePermission> RolePermissions { get; set; } = new List<RolePermission>();
}
