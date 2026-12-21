using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using TaskTracker.Models.Entities;

namespace TaskTracker.Infrastructure;

public class CookieAuthManager
{
    public async Task SignInUser(HttpContext httpContext, Employee employee, bool hasDR)
    {
        var claims = new List<Claim>
        {
            new Claim(ClaimTypes.NameIdentifier, employee.LanID),
            new Claim(ClaimTypes.Name, employee.EmployeeName),
            new Claim("Email", employee.Email ?? ""),
            new Claim("Designation", employee.Designation ?? ""),
            new Claim("Department", employee.Department ?? ""),
            new Claim("ManagerLanID", employee.ManagerLanID ?? ""),
            new Claim("HasDR", hasDR.ToString())
        };

        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        var principal = new ClaimsPrincipal(identity);

        await httpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            principal,
            new AuthenticationProperties
            {
                IsPersistent = false,
                ExpiresUtc = DateTimeOffset.UtcNow.AddHours(8)
            });
    }

    public async Task SignOutUser(HttpContext httpContext)
    {
        await httpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
    }
}
