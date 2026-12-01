
using System.Security.Claims;
using HeThongGiaSuToan.Web.Authorization;
using HeThongGiaSuToan.Web.Services;
using HeThongGiaSuToan.Web.ViewModels;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace HeThongGiaSuToan.Web.Controllers;

public class AccountController : Controller
{
    private static readonly (string Controller, string Action, string Policy)[] ManagementRoutes =
    [
        ("Admin", "Index", $"Permission:{PermissionCodes.DashboardView}"),
        ("Admin", "Accounts", $"Permission:{PermissionCodes.AccountsManage}"),
        ("Admin", "Profiles", $"Permission:{PermissionCodes.ProfilesManage}"),
        ("Admin", "Catalogs", $"Permission:{PermissionCodes.CatalogsManage}"),
        ("Admin", "Enrollments", $"Permission:{PermissionCodes.EnrollmentsManage}"),
        ("Roles", "Index", $"Permission:{PermissionCodes.RolesManage}")
    ];

    private readonly AccountService _accountService;
    private readonly IAuthorizationService _authorizationService;

    public AccountController(
        AccountService accountService,
        IAuthorizationService authorizationService)
    {
        _accountService = accountService;
        _authorizationService = authorizationService;
    }

    [HttpGet]
    public IActionResult Register()
    {
        return View(new RegisterAccountViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [EnableRateLimiting("registration")]
    public async Task<IActionResult> Register(RegisterAccountViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        AccountOperationResult result;

        try
        {
            result = await _accountService.RegisterAsync(model);
        }
        catch (EmailDeliveryException exception)
        {
            TempData["ErrorMessage"] =
                $"Tài khoản đã được tạo nhưng chưa gửi được email xác thực. " +
                $"Lỗi: {exception.Message} " +
                "Bạn hãy sử dụng chức năng gửi lại mã xác thực.";

            return RedirectToAction(
                nameof(VerifyEmail),
                new { email = model.Email.Trim() });
        }

        if (result.Status == AccountOperationStatus.UsernameTaken)
        {
            ModelState.AddModelError(
                nameof(model.UserName),
                "Tên đăng nhập đã được sử dụng.");

            return View(model);
        }

        if (result.Status == AccountOperationStatus.EmailTaken)
        {
            ModelState.AddModelError(
                nameof(model.Email),
                "Email đã được sử dụng.");

            return View(model);
        }

        if (result.Status != AccountOperationStatus.Success)
        {
            var message = result.Status switch
            {
                AccountOperationStatus.InvalidRole => "Vai trò đăng ký không hợp lệ.",
                AccountOperationStatus.InvalidVerificationMethod => "Cách kích hoạt tài khoản không hợp lệ.",
                _ => "Không thể hoàn tất đăng ký. Vui lòng thử lại."
            };

            ModelState.AddModelError(string.Empty, message);
            return View(model);
        }

        return model.VerificationMethod == "Otp"
            ? RedirectToAction(nameof(VerifyEmail), new { email = model.Email.Trim() })
            : RedirectToAction(nameof(RegistrationPending));
    }

    [HttpGet]
    public IActionResult RegistrationPending()
    {
        return View();
    }

    [HttpGet]
    public IActionResult VerifyEmail(string? email = null)
    {
        return View(new VerifyEmailViewModel
        {
            Email = email?.Trim() ?? string.Empty
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [EnableRateLimiting("otp")]
    public async Task<IActionResult> VerifyEmail(VerifyEmailViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var result = await _accountService.VerifyRegistrationAsync(
            model.Email,
            model.Code);

        if (result.Status == AccountOperationStatus.Success)
        {
            TempData["StatusMessage"] =
                "Email đã được xác thực và tài khoản đã được kích hoạt. Bạn có thể đăng nhập.";

            return RedirectToAction(nameof(Login));
        }

        ModelState.AddModelError(
            nameof(model.Code),
            result.Status == AccountOperationStatus.CodeExpired
                ? "Mã OTP đã hết hạn. Hãy gửi lại mã mới."
                : "Mã OTP không hợp lệ.");

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [EnableRateLimiting("otp")]
    public async Task<IActionResult> ResendVerificationCode(EmailViewModel model)
    {
        if (!ModelState.IsValid)
        {
            TempData["ErrorMessage"] = "Email không hợp lệ.";
            return RedirectToAction(nameof(VerifyEmail));
        }

        try
        {
            var result = await _accountService.ResendRegistrationCodeAsync(
                model.Email);

            TempData[
                result.Status == AccountOperationStatus.Success
                    ? "StatusMessage"
                    : "ErrorMessage"] =
                result.Status == AccountOperationStatus.Success
                    ? "Nếu tài khoản đang chờ xác thực, mã mới đã được gửi."
                    : result.Status == AccountOperationStatus.RateLimited
                        ? "Bạn đã gửi quá nhiều mã. Vui lòng thử lại sau 15 phút."
                        : "Nếu tài khoản đang chờ xác thực, mã mới đã được gửi.";
        }
        catch (EmailDeliveryException exception)
        {
            TempData["ErrorMessage"] = exception.Message;
        }

        return View(
            "VerifyEmail",
            new VerifyEmailViewModel
            {
                Email = model.Email.Trim()
            });
    }

    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        return View(new LoginViewModel
        {
            ReturnUrl = returnUrl
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var result = await _accountService.AuthenticateAsync(
            model.UserNameOrEmail,
            model.Password);

        if (result.Status != AccountOperationStatus.Success ||
            result.Account is null)
        {
            var message = result.Status switch
            {
                AccountOperationStatus.EmailUnverified =>
                    "Tài khoản chưa xác thực email.",

                AccountOperationStatus.PendingManagerApproval =>
                    "Tài khoản chưa được kích hoạt. Bạn có thể xác thực email bằng OTP hoặc chờ quản trị viên phê duyệt.",

                AccountOperationStatus.AccountLocked =>
                    "Tài khoản đã bị khóa.",

                AccountOperationStatus.DemoPasswordNotSet =>
                    "Tài khoản mẫu này chưa có mật khẩu hợp lệ. Quản lý cần đặt mật khẩu mới bằng công cụ AdminBootstrap; chuỗi DEMO_HASH trong CSDL không phải mật khẩu.",

                _ => "Tên đăng nhập/email hoặc mật khẩu không chính xác."
            };

            ModelState.AddModelError(string.Empty, message);
            return View(model);
        }

        var claims = new List<Claim>
        {
            new(
                ClaimTypes.NameIdentifier,
                result.Account.MaTaiKhoan.ToString()),

            new(
                ClaimTypes.Name,
                result.Account.TenDangNhap),

            new(
                ClaimTypes.Role,
                result.Account.VaiTro)
        };

        var identity = new ClaimsIdentity(
            claims,
            CookieAuthenticationDefaults.AuthenticationScheme);

        var principal = new ClaimsPrincipal(identity);

        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            principal,
            new AuthenticationProperties
            {
                IsPersistent = model.RememberMe,
                AllowRefresh = true
            });

        if (result.Account.VaiTro == "QuanLy")
        {
            return RedirectToAction("Index", "Home");
        }

        if (!string.IsNullOrWhiteSpace(model.ReturnUrl) &&
            Url.IsLocalUrl(model.ReturnUrl))
        {
            return LocalRedirect(model.ReturnUrl);
        }

        var managementRoute = await GetFirstManagementRouteAsync(principal);

        if (managementRoute is not null)
        {
            return RedirectToAction(
                managementRoute.Value.Action,
                managementRoute.Value.Controller);
        }

        return result.Account.VaiTro is "GiaoVien" or "GiaSu"
            ? RedirectToAction("Index", "Profile")
            : RedirectToAction("Index", "Home");
    }

    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(
            CookieAuthenticationDefaults.AuthenticationScheme);

        return RedirectToAction("Index", "Home");
    }

    private async Task<(string Controller, string Action)?>
        GetFirstManagementRouteAsync(ClaimsPrincipal principal)
    {
        foreach (var route in ManagementRoutes)
        {
            var authorizationResult =
                await _authorizationService.AuthorizeAsync(
                    principal,
                    resource: null,
                    policyName: route.Policy);

            if (authorizationResult.Succeeded)
            {
                return (route.Controller, route.Action);
            }
        }

        return null;
    }

    [HttpGet]
    public IActionResult ForgotPassword()
    {
        return View(new EmailViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [EnableRateLimiting("otp")]
    public async Task<IActionResult> ForgotPassword(EmailViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        try
        {
            var result = await _accountService.RequestPasswordResetAsync(
                model.Email);

            if (result.Status == AccountOperationStatus.RateLimited)
            {
                TempData["StatusMessage"] =
                    "Nếu email thuộc tài khoản hợp lệ, hãy chờ trước khi yêu cầu mã mới.";
            }
            else
            {
                TempData["StatusMessage"] =
                    "Nếu email thuộc tài khoản đang hoạt động, mã đặt lại sẽ được gửi đến email đó.";
            }

            return RedirectToAction(
                nameof(ResetPassword),
                new { email = model.Email.Trim() });
        }
        catch (EmailDeliveryException exception)
        {
            ModelState.AddModelError(string.Empty, exception.Message);
            return View(model);
        }
    }

    [HttpGet]
    public IActionResult ResetPassword(string? email = null)
    {
        return View(new ResetPasswordViewModel
        {
            Email = email?.Trim() ?? string.Empty
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [EnableRateLimiting("otp")]
    public async Task<IActionResult> ResetPassword(ResetPasswordViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var result = await _accountService.ResetPasswordAsync(model);

        if (result.Status == AccountOperationStatus.Success)
        {
            TempData["StatusMessage"] =
                "Mật khẩu đã được đặt lại. Hãy đăng nhập bằng mật khẩu mới.";

            return RedirectToAction(nameof(Login));
        }

        ModelState.AddModelError(
            nameof(model.Code),
            result.Status == AccountOperationStatus.CodeExpired
                ? "Mã OTP đã hết hạn. Hãy yêu cầu mã mới."
                : "Mã OTP không hợp lệ.");

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [EnableRateLimiting("otp")]
    public async Task<IActionResult> ResendPasswordResetCode(EmailViewModel model)
    {
        if (!ModelState.IsValid)
        {
            TempData["ErrorMessage"] = "Email không hợp lệ.";
            return RedirectToAction(nameof(ForgotPassword));
        }

        try
        {
            var result = await _accountService.RequestPasswordResetAsync(
                model.Email);

            TempData[
                result.Status == AccountOperationStatus.RateLimited
                    ? "ErrorMessage"
                    : "StatusMessage"] =
                result.Status == AccountOperationStatus.RateLimited
                    ? "Vui lòng đợi 15 phút trước khi yêu cầu mã khác."
                    : "Nếu email thuộc tài khoản đang hoạt động, mã mới sẽ được gửi.";
        }
        catch (EmailDeliveryException exception)
        {
            TempData["ErrorMessage"] = exception.Message;
        }

        return RedirectToAction(
            nameof(ResetPassword),
            new { email = model.Email.Trim() });
    }

    [HttpGet]
    public IActionResult AccessDenied()
    {
        return View();
    }
}
