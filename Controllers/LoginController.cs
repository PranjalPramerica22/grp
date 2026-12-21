using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using TaskTracker.DataAccess.Contracts;
using TaskTracker.Infrastructure;
using TaskTracker.Models.Entities;
using TaskTracker.Models.ViewModels;
using TaskTracker.Services.Contracts;

namespace TaskTracker.Controllers;

public class LoginController : Controller
{
    private readonly ILoginService _loginService;
    private readonly CookieAuthManager _cookieAuthManager;
    private readonly ADService _adService;
    private readonly IEmployeeDataAccess _employeeDataAccess;

    public LoginController(ILoginService loginService, CookieAuthManager cookieAuthManager, ADService adService, IEmployeeDataAccess employeeDataAccess)
    {
        _loginService = loginService;
        _cookieAuthManager = cookieAuthManager;
        _adService = adService;
        _employeeDataAccess = employeeDataAccess;
    }

    [HttpGet]
    public async Task<IActionResult> Index(bool loggedOut = false, string? ReturnUrl = null)
    {
        // Already logged in with valid cookie
        if (User.Identity?.IsAuthenticated == true &&
            !string.IsNullOrWhiteSpace(User.FindFirstValue(ClaimTypes.NameIdentifier)))
        {
            if (!string.IsNullOrEmpty(ReturnUrl) && Url.IsLocalUrl(ReturnUrl))
                return Redirect(ReturnUrl);
            return RedirectToAction("Index", "Dashboard");
        }

        var lanId = DetectWindowsLanId();

        // Auto-login ONLY if user did NOT explicitly logout
        if (!loggedOut && !string.IsNullOrWhiteSpace(lanId))
        {
            var signedIn = await TryADLogin(lanId);
            if (signedIn)
            {
                if (!string.IsNullOrEmpty(ReturnUrl) && Url.IsLocalUrl(ReturnUrl))
                    return Redirect(ReturnUrl);
                return RedirectToAction("Index", "Dashboard");
            }
        }

        ViewBag.ReturnUrl = ReturnUrl;
        return View(new LoginPageModel { CurrentMachineLanID = lanId });
    }

    [HttpPost]
    public async Task<IActionResult> LoginWithCurrentUser()
    {
        var lanId = DetectWindowsLanId();

        if (string.IsNullOrWhiteSpace(lanId))
        {
            return View("Index", new LoginPageModel
            {
                CurrentMachineLanID = "",
                ErrorMessage = "Could not detect Windows identity. Use LAN ID + Password."
            });
        }

        var signedIn = await TryADLogin(lanId);
        if (signedIn)
            return RedirectToAction("Index", "Dashboard");

        return View("Index", new LoginPageModel
        {
            CurrentMachineLanID = lanId,
            ErrorMessage = $"LAN ID '{lanId}' could not be validated."
        });
    }

    [HttpPost]
    public async Task<IActionResult> LoginWithCredentials(LoginPageModel model)
    {
        if (string.IsNullOrWhiteSpace(model.LanID) || string.IsNullOrWhiteSpace(model.Password))
        {
            model.CurrentMachineLanID = DetectWindowsLanId();
            model.ErrorMessage = "LAN ID and Password are required.";
            return View("Index", model);
        }

        var lanId = NormalizeLanId(model.LanID);

        // Try AD credential validation
        try
        {
            var adValid = _adService.ValidateCredentials(lanId, model.Password);
            if (adValid)
            {
                var signedIn = await TryADLogin(lanId);
                if (signedIn)
                    return RedirectToAction("Index", "Dashboard");
            }
        }
        catch { /* AD not available */ }

        // Try DB password
        try
        {
            var employee = await _loginService.ValidateByCredentials(lanId, model.Password);
            if (employee != null)
            {
                bool hasDR = false;
                try { hasDR = _adService.GetDirectReports(lanId).Count > 0; } catch { }
                await _cookieAuthManager.SignInUser(HttpContext, employee, hasDR);
                return RedirectToAction("Index", "Dashboard");
            }
        }
        catch { /* DB not available */ }

        model.CurrentMachineLanID = DetectWindowsLanId();
        model.ErrorMessage = "Invalid LAN ID or Password.";
        return View("Index", model);
    }

    [HttpGet]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction("Index", new { loggedOut = true });
    }

    /// <summary>
    /// Validates user from AD and signs them in. 
    /// If DB has the employee, uses DB data. Otherwise creates employee from AD info.
    /// </summary>
    private async Task<bool> TryADLogin(string lanId)
    {
        try
        {
            var adUser = _adService.GetUserAndManagerDetails(lanId);
            if (adUser == null || string.IsNullOrWhiteSpace(adUser.LanID))
                return false;

            // Always use AD data for profile when logging in via AD
            var employee = new Employee
            {
                LanID = adUser.LanID,
                EmployeeName = adUser.Name,
                Email = adUser.Email,
                Designation = adUser.Designation,
                Department = adUser.Department,
                ManagerLanID = adUser.ManagerLanID,
                IsActive = true
            };

            // Auto-insert into DB if first time login
            try
            {
                var existing = await _employeeDataAccess.GetEmployeeByLanId(adUser.LanID);
                if (existing == null)
                {
                    await _employeeDataAccess.InsertEmployee(employee);
                }
            }
            catch { /* DB insert failed — still allow login */ }

            // Get DR count from AD
            bool hasDR = false;
            try { hasDR = _adService.GetDirectReports(adUser.LanID).Count > 0; } catch { }

            await _cookieAuthManager.SignInUser(HttpContext, employee, hasDR);
            return true;
        }
        catch
        {
            return false;
        }
    }

    private string DetectWindowsLanId()
    {
        // IIS Windows Auth
        if (HttpContext.User?.Identity != null &&
            HttpContext.User.Identity.IsAuthenticated &&
            (HttpContext.User.Identity.AuthenticationType == "Negotiate" ||
             HttpContext.User.Identity.AuthenticationType == "NTLM"))
        {
            return NormalizeLanId(HttpContext.User.Identity.Name ?? "");
        }

        // Localhost: Environment.UserName (has digits = real user, no digits = service account)
        var envUser = Environment.UserName ?? "";
        if (envUser.Any(char.IsDigit))
            return NormalizeLanId(envUser);

        return "";
    }

    private static string NormalizeLanId(string lanId)
    {
        if (string.IsNullOrWhiteSpace(lanId)) return "";
        if (lanId.Contains('\\')) return lanId.Split('\\').Last();
        if (lanId.Contains('/')) return lanId.Split('/').Last();
        return lanId.Trim();
    }
}
