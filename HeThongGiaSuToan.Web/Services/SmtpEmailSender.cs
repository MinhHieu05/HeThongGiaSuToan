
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
                "Chưa cấu hình SMTP. Hãy kiểm tra cấu hình Email trong User Secrets.");
        }

        if (!MailboxAddress.TryParse(_settings.FromAddress, out var fromAddress) ||
            !MailboxAddress.TryParse(recipient, out var recipientAddress))
        {
            throw new EmailDeliveryException(
                "Địa chỉ email gửi hoặc nhận không hợp lệ.");
        }

        var message = new MimeMessage();

        message.From.Add(
            new MailboxAddress(_settings.FromName, fromAddress.Address));

        message.To.Add(recipientAddress);

        message.Subject = purpose == "QuenMatKhau"
            ? "Mã đặt lại mật khẩu - Gia Sư Toán"
            : "Mã xác thực - Gia Sư Toán";

        message.Body = new TextPart("plain")
        {
            Text = $"Mã của bạn là: {code}\n\n" +
                   "Mã có hiệu lực trong 5 phút. " +
                   "Nếu bạn không yêu cầu mã này, vui lòng bỏ qua email."
        };

        using var client = new SmtpClient();

        // Tạm thời bỏ qua kiểm tra trạng thái thu hồi chứng chỉ
        // để xử lý vấn đề kiểm tra chứng chỉ trên macOS.
        client.CheckCertificateRevocation = false;

        try
        {
            var socketOptions = _settings.UseSsl
                ? SecureSocketOptions.SslOnConnect
                : SecureSocketOptions.StartTls;

            _logger.LogInformation(
                "Đang kết nối SMTP tới {Host}:{Port}.",
                _settings.SmtpHost,
                _settings.SmtpPort);

            await client.ConnectAsync(
                _settings.SmtpHost,
                _settings.SmtpPort,
                socketOptions,
                cancellationToken);

            _logger.LogInformation("Kết nối SMTP thành công.");

            await client.AuthenticateAsync(
                _settings.UserName,
                _settings.Password,
                cancellationToken);

            _logger.LogInformation("Xác thực SMTP thành công.");

            await client.SendAsync(
    new SmtpSendRequest(message),
    cancellationToken);

            _logger.LogInformation(
                "Đã gửi email OTP tới {Recipient}.",
                recipient);

            await client.DisconnectAsync(
                true,
                cancellationToken);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception exception)
        {
            _logger.LogError(
                exception,
                "Không gửi được email OTP qua SMTP. Loại lỗi: {ErrorType}",
                exception.GetType().FullName);

            throw new EmailDeliveryException(
                "Không thể gửi email xác thực lúc này. Vui lòng kiểm tra cấu hình SMTP và thử lại.",
                exception);
        }
    }
}
