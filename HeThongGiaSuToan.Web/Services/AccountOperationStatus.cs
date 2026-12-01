namespace HeThongGiaSuToan.Web.Services;

public enum AccountOperationStatus
{
    Success,
    InvalidRole,
    InvalidVerificationMethod,
    UsernameTaken,
    EmailTaken,
    EmailUnverified,
    PendingManagerApproval,
    AccountLocked,
    DemoPasswordNotSet,
    InvalidCredentials,
    InvalidCode,
    CodeExpired,
    RateLimited,
    EmailUnavailable
}
