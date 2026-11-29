using System.ComponentModel.DataAnnotations;

namespace HeThongGiaSuToan.Web.ViewModels;

public class VerifyEmailViewModel
{
    [Required(ErrorMessage = "Vui lòng nhập email đăng ký.")]
    [EmailAddress(ErrorMessage = "Email không đúng định dạng.")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập mã OTP.")]
    [RegularExpression(@"^\d{6}$", ErrorMessage = "Mã OTP gồm 6 chữ số.")]
    public string Code { get; set; } = string.Empty;
}
