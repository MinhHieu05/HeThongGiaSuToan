using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace HeThongGiaSuToan.Web.ViewModels;

public class EnrollmentCreateViewModel
{
    public int MaHoSo { get; set; }
    public string HoTenGiaSu { get; set; } = string.Empty;

    [Range(1, int.MaxValue, ErrorMessage = "Vui lòng chọn lớp học.")]
    public int MaLopHoc { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập họ tên học viên.")]
    [StringLength(100, ErrorMessage = "Họ tên không được quá 100 ký tự.")]
    public string HoTenHocVien { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập số điện thoại.")]
    [StringLength(20, MinimumLength = 7, ErrorMessage = "Số điện thoại phải có từ 7 đến 20 ký tự.")]
    [RegularExpression(@"^[0-9+\s()\-]+$", ErrorMessage = "Số điện thoại không hợp lệ.")]
    public string SoDienThoai { get; set; } = string.Empty;

    [EmailAddress(ErrorMessage = "Email không hợp lệ.")]
    [StringLength(254, ErrorMessage = "Email không được quá 254 ký tự.")]
    public string? Email { get; set; }

    [StringLength(1000, ErrorMessage = "Nội dung không được quá 1000 ký tự.")]
    public string? NoiDungDangKy { get; set; }

    public IReadOnlyList<SelectListItem> LopHocs { get; set; } = [];
}
