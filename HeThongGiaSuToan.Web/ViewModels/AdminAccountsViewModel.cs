using HeThongGiaSuToan.Web.Models;

namespace HeThongGiaSuToan.Web.ViewModels;

public class AdminAccountsViewModel
{
    public IReadOnlyList<TaiKhoan> Accounts { get; init; } = [];
    public IReadOnlyList<AccessRole> Roles { get; init; } = [];
    public int CurrentAccountId { get; init; }
}
