using System.IO;
using System.Net.Sockets;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;

namespace HeThongGiaSuToan.Web.Services;

public class SmtpEmailSender : IEmailSender
{
    private readonly EmailSettings _settings;
    private readonly ILogger<SmtpEmailSender> _logger;

    public SmtpEmailSender(
        IOptions<EmailSettings> options,
        ILogger<SmtpEmailSender> logger)
    {
        _settings = options.Value;
        _logger = logger;
    }

    public async Task SendOtpAsync(
        string recipient,
        string code,
        string purpose,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(_settings.SmtpHost) ||
            _settings.SmtpPort is < 1 or > 65535 ||
            string.IsNullOrWhiteSpace(_settings.UserName) ||
            string.IsNullOrWhiteSpace(_settings.Password) ||
            string.IsNullOrWhiteSpace(_settings.FromAddress))
        {
            throw new EmailDeliveryException(
                "Chưa cấu hình SMTP. Hãy thiết lập các biến môi trường Email__SmtpHost, Email__SmtpPort, Email__UserName, Email__Password và Email__FromAddress.");
        }

        if (!MailboxAddress.TryParse(_settings.FromAddress, out var fromAddress) ||
            !MailboxAddress.TryParse(recipient, out var recipientAddress))
        {
            throw new EmailDeliveryException("Địa chỉ email gửi hoặc nhận không hợp lệ.");
        }

        var message = new MimeMessage();
        message.From.Add(new MailboxAddress(_settings.FromName, fromAddress.Address));
        message.To.Add(recipientAddress);
        message.Subject = purpose == "QuenMatKhau"
            ? "Mã đặt lại mật khẩu - Gia Sư Toán"
            : "Mã xác thực - Gia Sư Toán";
        message.Body = new TextPart("plain")
        {
            Text = $"Mã của bạn là: {code}\n\nMã có hiệu lực trong 5 phút. Nếu bạn không yêu cầu mã này, vui lòng bỏ qua email."
        };

        using var client = new SmtpClient();
        try
        {
            var socketOptions = _settings.UseSsl
                ? SecureSocketOptions.SslOnConnect
                : SecureSocketOptions.StartTls;

            await client.ConnectAsync(
                _settings.SmtpHost,
                _settings.SmtpPort,
                socketOptions,
                cancellationToken);
            await client.AuthenticateAsync(
                _settings.UserName,
                _settings.Password,
                cancellationToken);
            await client.SendAsync(new SmtpSendRequest(message), cancellationToken);
            await client.DisconnectAsync(true, cancellationToken);
        }
        catch (Exception exception) when (
            exception is SmtpCommandException or
                SmtpProtocolException or
                MailKit.ServiceNotConnectedException or
                MailKit.ServiceNotAuthenticatedException or
                MailKit.Security.AuthenticationException or
                System.Security.Authentication.AuthenticationException or
                SocketException or
                IOException or
                TimeoutException)
        {
            _logger.LogError(exception, "Không gửi được email OTP qua SMTP.");
            throw new EmailDeliveryException(
                "Không thể gửi email xác thực lúc này. Vui lòng kiểm tra cấu hình SMTP và thử lại.",
                exception);
        }
    }
}
