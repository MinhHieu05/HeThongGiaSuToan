using HeThongGiaSuToan.Web.Models;

namespace HeThongGiaSuToan.Web.Services;

public sealed record AccountOperationResult(
    AccountOperationStatus Status,
    TaiKhoan? Account = null);
