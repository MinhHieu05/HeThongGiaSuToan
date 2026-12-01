using System.ComponentModel.DataAnnotations;

namespace HeThongGiaSuToan.Web.ViewModels;

public class EmailViewModel
{
    [Required(ErrorMessage = "Vui lòng nhập email.")]
    [EmailAddress(ErrorMessage = "Email không đúng định dạng.")]
    public string Email { get; set; } = string.Empty;
}
