using System.Globalization;
using HeThongGiaSuToan.Web.Data;
using HeThongGiaSuToan.Web.Models;
using HeThongGiaSuToan.Web.ViewModels;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace HeThongGiaSuToan.Web.Services;

public class AccountService
{
    private const string TeacherRole = "GiaoVien";
    private const string TutorRole = "GiaSu";
    private const string OtpVerificationMethod = "Otp";
    private const string ManagerApprovalMethod = "ManagerApproval";
    private const string PendingApprovalStatus = "ChoXacThuc";
    private const string ActiveStatus = "HoatDong";
    private const string LockedStatus = "BiKhoa";
    private const string RegistrationPurpose = "DangKy";
    private const string PasswordResetPurpose = "QuenMatKhau";
    private const string UnusedCodeStatus = "ChuaSuDung";
    private const string UsedCodeStatus = "DaSuDung";
    private const string ExpiredCodeStatus = "HetHan";
    private static readonly TimeSpan CodeLifetime = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan ResendWindow = TimeSpan.FromMinutes(15);
    private const int MaximumSendsPerWindow = 3;

    private readonly ApplicationDbContext _dbContext;
    private readonly IPasswordHasher<TaiKhoan> _passwordHasher;
    private readonly IEmailSender _emailSender;

    public AccountService(
        ApplicationDbContext dbContext,
        IPasswordHasher<TaiKhoan> passwordHasher,
        IEmailSender emailSender)
    {
        _dbContext = dbContext;
        _passwordHasher = passwordHasher;
        _emailSender = emailSender;
    }

    public async Task<AccountOperationResult> RegisterAsync(RegisterAccountViewModel model)
    {
        var userName = model.UserName.Trim();
        var email = model.Email.Trim();
        var normalizedUserName = userName.ToLowerInvariant();
        var normalizedEmail = email.ToLowerInvariant();

        if (model.Role is not (TeacherRole or TutorRole))
        {
            return new AccountOperationResult(AccountOperationStatus.InvalidRole);
        }

        if (model.VerificationMethod is not (OtpVerificationMethod or ManagerApprovalMethod))
        {
            return new AccountOperationResult(AccountOperationStatus.InvalidVerificationMethod);
        }

        if (await _dbContext.TaiKhoans.AnyAsync(
                account => account.TenDangNhap.ToLower() == normalizedUserName))
        {
            return new AccountOperationResult(AccountOperationStatus.UsernameTaken);
        }

        if (await _dbContext.TaiKhoans.AnyAsync(
                account => account.Email.ToLower() == normalizedEmail))
        {
            return new AccountOperationResult(AccountOperationStatus.EmailTaken);
        }

        var account = new TaiKhoan
        {
            TenDangNhap = userName,
            Email = email,
            SoDienThoai = string.IsNullOrWhiteSpace(model.PhoneNumber)
                ? null
                : model.PhoneNumber.Trim(),
            VaiTro = model.Role,
            TrangThai = PendingApprovalStatus,
            NgayTao = DateTimeOffset.UtcNow.ToString("O", CultureInfo.InvariantCulture)
        };
        account.MatKhau = _passwordHasher.HashPassword(account, model.Password);

        await using var transaction = await _dbContext.Database.BeginTransactionAsync();
        _dbContext.TaiKhoans.Add(account);
        await _dbContext.SaveChangesAsync();

        var role = await _dbContext.AccessRoles
            .SingleAsync(item => item.TenVaiTro == model.Role);
        _dbContext.AccountRoles.Add(new AccountRole
        {
            MaTaiKhoan = account.MaTaiKhoan,
            MaVaiTro = role.MaVaiTro
        });
        await _dbContext.SaveChangesAsync();
        await transaction.CommitAsync();

        if (model.VerificationMethod == OtpVerificationMethod)
        {
            await IssueOtpAsync(account, RegistrationPurpose);
        }

        return new AccountOperationResult(AccountOperationStatus.Success);
    }

    public async Task<AccountOperationResult> VerifyRegistrationAsync(string email, string code)
    {
        var account = await FindAccountByEmailAsync(email);
        if (account is null ||
            account.TrangThai != PendingApprovalStatus ||
            await IsRegistrationEmailVerifiedAsync(account.MaTaiKhoan))
        {
            return new AccountOperationResult(AccountOperationStatus.InvalidCode);
        }

        await using var transaction = await _dbContext.Database.BeginTransactionAsync();
        var otpResult = await GetValidOtpAsync(account, RegistrationPurpose, code);
        if (otpResult.Status != AccountOperationStatus.Success)
        {
            if (otpResult.Status == AccountOperationStatus.CodeExpired)
            {
                await _dbContext.SaveChangesAsync();
                await transaction.CommitAsync();
            }

            return new AccountOperationResult(otpResult.Status);
        }

        otpResult.Otp!.TrangThai = UsedCodeStatus;
        account.TrangThai = ActiveStatus;
        await _dbContext.SaveChangesAsync();
        await transaction.CommitAsync();
        return new AccountOperationResult(AccountOperationStatus.Success, account);
    }

    public async Task<AccountOperationResult> ResendRegistrationCodeAsync(string email)
    {
        var account = await FindAccountByEmailAsync(email);
        if (account is null ||
            account.TrangThai != PendingApprovalStatus ||
            await IsRegistrationEmailVerifiedAsync(account.MaTaiKhoan))
        {
            return new AccountOperationResult(AccountOperationStatus.InvalidCode);
        }

        var status = await IssueOtpAsync(account, RegistrationPurpose);
        if (status != AccountOperationStatus.Success)
        {
            return new AccountOperationResult(status);
        }

        return new AccountOperationResult(AccountOperationStatus.Success);
    }

    public async Task<AccountOperationResult> AuthenticateAsync(
        string userNameOrEmail,
        string password)
    {
        var identifier = userNameOrEmail.Trim().ToLowerInvariant();
        var account = await _dbContext.TaiKhoans
            .SingleOrDefaultAsync(candidate =>
                candidate.TenDangNhap.ToLower() == identifier ||
                candidate.Email.ToLower() == identifier);

        if (account is null)
        {
            return new AccountOperationResult(AccountOperationStatus.InvalidCredentials);
        }

        if (account.MatKhau.StartsWith("DEMO_HASH_", StringComparison.Ordinal))
        {
            return new AccountOperationResult(AccountOperationStatus.DemoPasswordNotSet);
        }

        PasswordVerificationResult verificationResult;
        try
        {
            verificationResult = _passwordHasher.VerifyHashedPassword(
                account,
                account.MatKhau,
                password);
        }
        catch (FormatException)
        {
            return new AccountOperationResult(AccountOperationStatus.InvalidCredentials);
        }

        if (verificationResult == PasswordVerificationResult.Failed)
        {
            return new AccountOperationResult(AccountOperationStatus.InvalidCredentials);
        }

        if (verificationResult == PasswordVerificationResult.SuccessRehashNeeded)
        {
            account.MatKhau = _passwordHasher.HashPassword(account, password);
            await _dbContext.SaveChangesAsync();
        }

        if (account.TrangThai == LockedStatus)
        {
            return new AccountOperationResult(AccountOperationStatus.AccountLocked);
        }

        if (account.TrangThai == PendingApprovalStatus)
        {
            return new AccountOperationResult(AccountOperationStatus.PendingManagerApproval, account);
        }

        if (account.TrangThai != ActiveStatus)
        {
            return new AccountOperationResult(AccountOperationStatus.EmailUnverified);
        }

        return new AccountOperationResult(AccountOperationStatus.Success, account);
    }

    public async Task<AccountOperationResult> RequestPasswordResetAsync(string email)
    {
        var account = await FindAccountByEmailAsync(email);
        if (account is null || account.TrangThai != ActiveStatus)
        {
            return new AccountOperationResult(AccountOperationStatus.Success);
        }

        var status = await IssueOtpAsync(account, PasswordResetPurpose);
        if (status != AccountOperationStatus.Success)
        {
            return new AccountOperationResult(status);
        }

        return new AccountOperationResult(AccountOperationStatus.Success);
    }

    public async Task<AccountOperationResult> ResetPasswordAsync(ResetPasswordViewModel model)
    {
        var account = await FindAccountByEmailAsync(model.Email);
        if (account is null || account.TrangThai != ActiveStatus)
        {
            return new AccountOperationResult(AccountOperationStatus.InvalidCode);
        }

        await using var transaction = await _dbContext.Database.BeginTransactionAsync();
        var otpResult = await GetValidOtpAsync(account, PasswordResetPurpose, model.Code);
        if (otpResult.Status != AccountOperationStatus.Success)
        {
            if (otpResult.Status == AccountOperationStatus.CodeExpired)
            {
                await _dbContext.SaveChangesAsync();
                await transaction.CommitAsync();
            }

            return new AccountOperationResult(otpResult.Status);
        }

        account.MatKhau = _passwordHasher.HashPassword(account, model.NewPassword);
        otpResult.Otp!.TrangThai = UsedCodeStatus;
        await _dbContext.SaveChangesAsync();
        await transaction.CommitAsync();
        return new AccountOperationResult(AccountOperationStatus.Success);
    }

    private async Task<AccountOperationStatus> IssueOtpAsync(TaiKhoan account, string purpose)
    {
        var now = DateTimeOffset.UtcNow;
        var windowStart = now - ResendWindow;
        var createdTimes = await _dbContext.MaXacThucs
            .AsNoTracking()
            .Where(otp => otp.MaTaiKhoan == account.MaTaiKhoan && otp.MucDich == purpose)
            .Select(otp => otp.ThoiGianTao)
            .ToListAsync();

        var recentSends = createdTimes.Count(createdAt =>
            DateTimeOffset.TryParse(
                createdAt,
                CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
                out var createdTime) &&
            createdTime >= windowStart);

        if (recentSends >= MaximumSendsPerWindow)
        {
            return AccountOperationStatus.RateLimited;
        }

        var code = OtpCodeHasher.GenerateCode();
        await _emailSender.SendOtpAsync(account.Email, code, purpose);
        var otpCreatedAt = DateTimeOffset.UtcNow;

        await using var transaction = await _dbContext.Database.BeginTransactionAsync();
        var previousCodes = await _dbContext.MaXacThucs
            .Where(otp =>
                otp.MaTaiKhoan == account.MaTaiKhoan &&
                otp.MucDich == purpose &&
                otp.TrangThai == UnusedCodeStatus)
            .ToListAsync();
        foreach (var previousCode in previousCodes)
        {
            previousCode.TrangThai = ExpiredCodeStatus;
        }

        _dbContext.MaXacThucs.Add(CreateOtpRecord(account, purpose, code, otpCreatedAt));
        await _dbContext.SaveChangesAsync();
        await transaction.CommitAsync();
        return AccountOperationStatus.Success;
    }

    private static MaXacThuc CreateOtpRecord(
        TaiKhoan account,
        string purpose,
        string code,
        DateTimeOffset createdAt)
    {
        return new MaXacThuc
        {
            MaTaiKhoan = account.MaTaiKhoan,
            MaOTPHash = OtpCodeHasher.Hash(code),
            MucDich = purpose,
            ThoiGianTao = createdAt.ToString("O", CultureInfo.InvariantCulture),
            ThoiGianHetHan = createdAt.Add(CodeLifetime).ToString("O", CultureInfo.InvariantCulture),
            TrangThai = UnusedCodeStatus
        };
    }

    private async Task<(AccountOperationStatus Status, MaXacThuc? Otp)> GetValidOtpAsync(
        TaiKhoan account,
        string purpose,
        string code)
    {
        var otp = await _dbContext.MaXacThucs
            .Where(candidate =>
                candidate.MaTaiKhoan == account.MaTaiKhoan &&
                candidate.MucDich == purpose &&
                candidate.TrangThai == UnusedCodeStatus)
            .OrderByDescending(candidate => candidate.ThoiGianTao)
            .ThenByDescending(candidate => candidate.MaXacThucId)
            .FirstOrDefaultAsync();

        if (otp is null || !OtpCodeHasher.Verify(code, otp.MaOTPHash))
        {
            return (AccountOperationStatus.InvalidCode, otp);
        }

        if (!DateTimeOffset.TryParse(
                otp.ThoiGianHetHan,
                CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
                out var expiresAt) ||
            expiresAt <= DateTimeOffset.UtcNow)
        {
            otp.TrangThai = ExpiredCodeStatus;
            return (AccountOperationStatus.CodeExpired, otp);
        }

        return (AccountOperationStatus.Success, otp);
    }

    private Task<TaiKhoan?> FindAccountByEmailAsync(string email)
    {
        var normalizedEmail = email.Trim().ToLowerInvariant();
        return _dbContext.TaiKhoans.SingleOrDefaultAsync(
            account => account.Email.ToLower() == normalizedEmail);
    }

    private Task<bool> IsRegistrationEmailVerifiedAsync(int accountId)
    {
        return _dbContext.MaXacThucs.AnyAsync(otp =>
            otp.MaTaiKhoan == accountId &&
            otp.MucDich == RegistrationPurpose &&
            otp.TrangThai == UsedCodeStatus);
    }
}
