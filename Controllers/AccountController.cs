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

        var result = await _accountService.RegisterAsync(model);
        if (result.Status == AccountOperationStatus.UsernameTaken)
        {
            ModelState.AddModelError(nameof(model.UserName), "Tên đăng nhập đã được sử dụng.");
            return View(model);
        }

        if (result.Status == AccountOperationStatus.EmailTaken)
        {
            ModelState.AddModelError(nameof(model.Email), "Email đã được sử dụng.");
            return View(model);
        }

        if (result.Status != AccountOperationStatus.Success)
        {
            var message = result.Status == AccountOperationStatus.InvalidRole
                ? "Vai trò đăng ký không hợp lệ."
                : "Không thể hoàn tất đăng ký. Vui lòng thử lại.";
            ModelState.AddModelError(string.Empty, message);
            return View(model);
        }

        return RedirectToAction(nameof(RegistrationPending));
    }

    [HttpGet]
    public IActionResult RegistrationPending()
    {
        return View();
    }

    [HttpGet]
    public IActionResult VerifyEmail(string? email = null)
    {
        return View(new VerifyEmailViewModel { Email = email?.Trim() ?? string.Empty });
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

        var result = await _accountService.VerifyRegistrationAsync(model.Email, model.Code);
        if (result.Status == AccountOperationStatus.PendingManagerApproval)
        {
            TempData["StatusMessage"] = "Email đã được xác thực. Tài khoản hiện đang chờ quản lý duyệt.";
            return RedirectToAction(nameof(RegistrationPending));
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
            var result = await _accountService.ResendRegistrationCodeAsync(model.Email);
            TempData[result.Status == AccountOperationStatus.Success ? "StatusMessage" : "ErrorMessage"] =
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

        return View("VerifyEmail", new VerifyEmailViewModel { Email = model.Email.Trim() });
    }

    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        return View(new LoginViewModel { ReturnUrl = returnUrl });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var result = await _accountService.AuthenticateAsync(model.UserNameOrEmail, model.Password);
        if (result.Status != AccountOperationStatus.Success || result.Account is null)
        {
            var message = result.Status switch
            {
                AccountOperationStatus.EmailUnverified => "Tài khoản chưa xác thực email.",
                AccountOperationStatus.PendingManagerApproval => "Tài khoản đang chờ quản lý duyệt trước khi được đăng nhập.",
                AccountOperationStatus.AccountLocked => "Tài khoản đã bị khóa.",
                _ => "Tên đăng nhập/email hoặc mật khẩu không chính xác."
            };
            ModelState.AddModelError(string.Empty, message);
            return View(model);
        }

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, result.Account.MaTaiKhoan.ToString()),
            new(ClaimTypes.Name, result.Account.TenDangNhap),
            new(ClaimTypes.Role, result.Account.VaiTro)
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

        if (!string.IsNullOrWhiteSpace(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
        {
            return LocalRedirect(model.ReturnUrl);
        }

        var managementRoute = await GetFirstManagementRouteAsync(principal);
        if (managementRoute is not null)
        {
            return RedirectToAction(managementRoute.Value.Action, managementRoute.Value.Controller);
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
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction("Index", "Home");
    }

    private async Task<(string Controller, string Action)?> GetFirstManagementRouteAsync(
        ClaimsPrincipal principal)
    {
        foreach (var route in ManagementRoutes)
        {
            var authorizationResult = await _authorizationService.AuthorizeAsync(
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
            var result = await _accountService.RequestPasswordResetAsync(model.Email);
            if (result.Status == AccountOperationStatus.RateLimited)
            {
                TempData["StatusMessage"] = "Nếu email thuộc tài khoản hợp lệ, hãy chờ trước khi yêu cầu mã mới.";
            }
            else
            {
                TempData["StatusMessage"] = "Nếu email thuộc tài khoản đang hoạt động, mã đặt lại sẽ được gửi đến email đó.";
            }

            return RedirectToAction(nameof(ResetPassword), new { email = model.Email.Trim() });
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
        return View(new ResetPasswordViewModel { Email = email?.Trim() ?? string.Empty });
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
            TempData["StatusMessage"] = "Mật khẩu đã được đặt lại. Hãy đăng nhập bằng mật khẩu mới.";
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
            var result = await _accountService.RequestPasswordResetAsync(model.Email);
            TempData[result.Status == AccountOperationStatus.RateLimited ? "ErrorMessage" : "StatusMessage"] =
                result.Status == AccountOperationStatus.RateLimited
                    ? "Vui lòng đợi 15 phút trước khi yêu cầu mã khác."
                    : "Nếu email thuộc tài khoản đang hoạt động, mã mới sẽ được gửi.";
        }
        catch (EmailDeliveryException exception)
        {
            TempData["ErrorMessage"] = exception.Message;
        }

        return RedirectToAction(nameof(ResetPassword), new { email = model.Email.Trim() });
    }

    [HttpGet]
    public IActionResult AccessDenied()
    {
        return View();
    }
}
