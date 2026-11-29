using HeThongGiaSuToan.Web.Models;

namespace HeThongGiaSuToan.Web.ViewModels;

public class TutorSearchViewModel
{
    public IReadOnlyList<HoSoCaNhan> Profiles { get; init; } = [];
    public IReadOnlyList<string> Areas { get; init; } = [];
    public IReadOnlyList<string> EducationLevels { get; init; } = [];
    public IReadOnlyList<LopHoc> Classes { get; init; } = [];
    public IReadOnlyList<HinhThucGiangDay> TeachingMethods { get; init; } = [];

    public string? Query { get; init; }
    public string? Area { get; init; }
    public string? EducationLevel { get; init; }
    public int? ClassId { get; init; }
    public int? TeachingMethodId { get; init; }
    public int? MaximumFee { get; init; }

    public int TotalResults { get; init; }
    public int Page { get; init; }
    public int PageSize { get; init; }
    public int TotalPages { get; init; }
}
