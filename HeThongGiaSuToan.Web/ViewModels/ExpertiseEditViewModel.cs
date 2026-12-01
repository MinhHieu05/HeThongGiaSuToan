using System.ComponentModel.DataAnnotations;

namespace HeThongGiaSuToan.Web.ViewModels;

public class ExpertiseEditViewModel
{
    [Required(ErrorMessage = "Vui lòng nhập trình độ.")]
    [StringLength(100, ErrorMessage = "Trình độ không được quá 100 ký tự.")]
    public string TrinhDo { get; set; } = string.Empty;

    [StringLength(150, ErrorMessage = "Chuyên ngành không được quá 150 ký tự.")]
    public string? ChuyenNganh { get; set; }

    [StringLength(255, ErrorMessage = "Bằng cấp không được quá 255 ký tự.")]
    public string? BangCap { get; set; }

    [StringLength(500, ErrorMessage = "Kinh nghiệm không được quá 500 ký tự.")]
    public string? KinhNghiemGiangDay { get; set; }

    [StringLength(255, ErrorMessage = "Đối tượng giảng dạy không được quá 255 ký tự.")]
    public string? DoiTuongGiangDay { get; set; }

    [Range(0, 100_000_000, ErrorMessage = "Học phí phải nằm trong khoảng 0 đến 100.000.000 đồng.")]
    public int HocPhi { get; set; }

    [Required(ErrorMessage = "Vui lòng chọn đơn vị học phí.")]
    [StringLength(50)]
    public string DonViHocPhi { get; set; } = string.Empty;

    [StringLength(2000, ErrorMessage = "Mô tả chuyên môn không được quá 2000 ký tự.")]
    public string? MoTaChuyenMon { get; set; }
}
