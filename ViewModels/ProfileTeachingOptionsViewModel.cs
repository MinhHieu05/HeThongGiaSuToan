namespace HeThongGiaSuToan.Web.ViewModels;

public class ProfileTeachingOptionsViewModel
{
    public List<int> SelectedClassIds { get; set; } = [];
    public List<int> SelectedTeachingMethodIds { get; set; } = [];
    public IReadOnlyList<ProfileOptionViewModel> Classes { get; set; } = [];
    public IReadOnlyList<ProfileOptionViewModel> TeachingMethods { get; set; } = [];
}

public class ProfileOptionViewModel
{
    public int Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public bool IsSelected { get; init; }
}
