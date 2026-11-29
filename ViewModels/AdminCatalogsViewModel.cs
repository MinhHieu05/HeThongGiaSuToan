using HeThongGiaSuToan.Web.Models;

namespace HeThongGiaSuToan.Web.ViewModels;

public class AdminCatalogsViewModel
{
    public IReadOnlyList<LopHoc> Classes { get; init; } = [];
    public IReadOnlyList<HinhThucGiangDay> TeachingMethods { get; init; } = [];
}
