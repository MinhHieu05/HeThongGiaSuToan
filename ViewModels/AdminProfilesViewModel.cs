using HeThongGiaSuToan.Web.Models;

namespace HeThongGiaSuToan.Web.ViewModels;

public class AdminProfilesViewModel
{
    public IReadOnlyList<HoSoCaNhan> Profiles { get; init; } = [];
}
