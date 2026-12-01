using HeThongGiaSuToan.Web.Models;

namespace HeThongGiaSuToan.Web.ViewModels;

public class AdminEnrollmentsViewModel
{
    public IReadOnlyList<DangKyHoc> Requests { get; init; } = [];
}
