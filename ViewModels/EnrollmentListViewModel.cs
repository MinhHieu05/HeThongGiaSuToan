using HeThongGiaSuToan.Web.Models;

namespace HeThongGiaSuToan.Web.ViewModels;

public class EnrollmentListViewModel
{
    public IReadOnlyList<DangKyHoc> Requests { get; init; } = [];
}
