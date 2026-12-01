using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace HeThongGiaSuToan.Web.ViewModels;

public class ProfileEditViewModel
{
    [Required(ErrorMessage = "Vui lòng nhập họ tên.")]
    [StringLength(100, ErrorMessage = "Họ tên không được quá 100 ký tự.")]
    public string HoTen { get; set; } = string.Empty;

    [DataType(DataType.Date)]
    [DisplayFormat(DataFormatString = "{0:yyyy-MM-dd}", ApplyFormatInEditMode = true)]
    public DateTime? NgaySinh { get; set; }

    [StringLength(20)]
    public string? GioiTinh { get; set; }

    [StringLength(255, ErrorMessage = "Địa chỉ không được quá 255 ký tự.")]
    public string? DiaChi { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập khu vực giảng dạy.")]
    [StringLength(100, ErrorMessage = "Khu vực không được quá 100 ký tự.")]
    public string KhuVuc { get; set; } = string.Empty;

    [StringLength(2000, ErrorMessage = "Mô tả không được quá 2000 ký tự.")]
    public string? MoTaBanThan { get; set; }

    public IFormFile? AnhDaiDien { get; set; }
    public string? AnhDaiDienHienTai { get; set; }
}
