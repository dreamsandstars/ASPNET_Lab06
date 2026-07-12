using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using SecureBookstore.Mvc.Models;
using SecureBookstore.Mvc.Services;
using SecureBookstore.Mvc.ViewModels;

namespace SecureBookstore.Mvc.Controllers
{
    [AllowAnonymous]
    public class AccountController : Controller
    {
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IAuditLogService _auditLogService;

        public AccountController(
            SignInManager<ApplicationUser> signInManager,
            UserManager<ApplicationUser> userManager,
            IAuditLogService auditLogService)
        {
            _signInManager = signInManager;
            _userManager = userManager;
            _auditLogService = auditLogService;
        }

        [HttpGet]
        public IActionResult Register()
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                return RedirectToAction("Index", "Home");
            }
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(AccountRegisterViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var user = new ApplicationUser { UserName = model.Email, Email = model.Email };
            var result = await _userManager.CreateAsync(user, model.Password);

            if (result.Succeeded)
            {
                // Assign default role "User"
                await _userManager.AddToRoleAsync(user, "User");

                // Audit log registration
                await _auditLogService.LogAsync(
                    action: "Register",
                    entityName: "ApplicationUser",
                    entityId: user.Id,
                    username: user.Email,
                    ipAddress: HttpContext.Connection.RemoteIpAddress?.ToString() ?? "Unknown",
                    result: "Success",
                    note: "New account registered successfully."
                );

                TempData["RegisterSuccess"] = "Account registered successfully! Please sign in.";
                return RedirectToAction("Login", new { email = model.Email });
            }

            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }

            return View(model);
        }

        [HttpGet]
        public IActionResult Login(string? email = null, string? returnUrl = null)
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                return RedirectToAction("Index", "Home");
            }
            ViewData["ReturnUrl"] = returnUrl;
            
            var model = new AccountLoginViewModel();
            if (!string.IsNullOrEmpty(email))
            {
                model.Email = email;
            }
            
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(AccountLoginViewModel model, string? returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var result = await _signInManager.PasswordSignInAsync(
                model.Email,
                model.Password,
                model.RememberMe,
                lockoutOnFailure: true
            );

            var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "Unknown";

            if (result.Succeeded)
            {
                await _auditLogService.LogAsync(
                    action: "Login",
                    entityName: "ApplicationUser",
                    entityId: model.Email,
                    username: model.Email,
                    ipAddress: ipAddress,
                    result: "Success",
                    note: "User logged in successfully."
                );

                if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                {
                    return Redirect(returnUrl);
                }
                return RedirectToAction("Index", "Home");
            }

            if (result.IsLockedOut)
            {
                await _auditLogService.LogAsync(
                    action: "AccountLockout",
                    entityName: "ApplicationUser",
                    entityId: model.Email,
                    username: model.Email,
                    ipAddress: ipAddress,
                    result: "Failure",
                    note: "Account locked out due to too many failed login attempts."
                );

                ModelState.AddModelError(string.Empty, "This account has been locked out due to multiple failed login attempts. Please try again in 15 minutes.");
                return View(model);
            }

            await _auditLogService.LogAsync(
                action: "Login",
                entityName: "ApplicationUser",
                entityId: model.Email,
                username: model.Email,
                ipAddress: ipAddress,
                result: "Failure",
                note: "Failed login attempt."
            );

            ModelState.AddModelError(string.Empty, "Invalid login attempt.");
            return View(model);
        }

        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            var username = User.Identity?.Name ?? "Unknown";
            var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "Unknown";

            await _signInManager.SignOutAsync();

            await _auditLogService.LogAsync(
                action: "Logout",
                entityName: "ApplicationUser",
                entityId: username,
                username: username,
                ipAddress: ipAddress,
                result: "Success",
                note: "User logged out."
            );

            return RedirectToAction("Login", "Account");
        }

        [HttpGet]
        public async Task<IActionResult> AccessDenied(string? returnUrl = null)
        {
            var username = User.Identity?.Name ?? "Anonymous";
            var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "Unknown";

            await _auditLogService.LogAsync(
                action: "AccessDenied",
                entityName: "Route",
                entityId: returnUrl ?? "Unknown",
                username: username,
                ipAddress: ipAddress,
                result: "Warning",
                note: $"Access denied for URL: {returnUrl}"
            );

            return View();
        }
    }
}
