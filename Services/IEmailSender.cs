namespace HeThongGiaSuToan.Web.Services;

public interface IEmailSender
{
    Task SendOtpAsync(
        string recipient,
        string code,
        string purpose,
        CancellationToken cancellationToken = default);
}
