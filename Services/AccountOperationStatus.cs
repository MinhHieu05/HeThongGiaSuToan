namespace HeThongGiaSuToan.Web.Services;

public enum AccountOperationStatus
{
    Success,
    InvalidRole,
    UsernameTaken,
    EmailTaken,
    EmailUnverified,
    PendingManagerApproval,
    AccountLocked,
    InvalidCredentials,
    InvalidCode,
    CodeExpired,
    RateLimited,
    EmailUnavailable
}
