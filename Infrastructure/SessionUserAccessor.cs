using System.Security.Claims;

namespace TaskTracker.Infrastructure;

public class SessionUserAccessor
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public SessionUserAccessor(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    public string GetCurrentLanID()
    {
        return _httpContextAccessor.HttpContext?.User?.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
    }

    public string GetCurrentUserName()
    {
        return _httpContextAccessor.HttpContext?.User?.FindFirstValue(ClaimTypes.Name) ?? string.Empty;
    }

    public string GetCurrentEmail()
    {
        return _httpContextAccessor.HttpContext?.User?.FindFirstValue("Email") ?? string.Empty;
    }

    public string GetCurrentDesignation()
    {
        return _httpContextAccessor.HttpContext?.User?.FindFirstValue("Designation") ?? string.Empty;
    }

    public string GetCurrentDepartment()
    {
        return _httpContextAccessor.HttpContext?.User?.FindFirstValue("Department") ?? string.Empty;
    }

    public string GetManagerLanID()
    {
        return _httpContextAccessor.HttpContext?.User?.FindFirstValue("ManagerLanID") ?? string.Empty;
    }

    public bool HasDirectReports()
    {
        var hasDR = _httpContextAccessor.HttpContext?.User?.FindFirstValue("HasDR");
        return hasDR == "True";
    }
}
