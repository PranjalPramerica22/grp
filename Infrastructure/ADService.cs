using System.DirectoryServices;
using System.DirectoryServices.AccountManagement;
using Microsoft.Extensions.Caching.Memory;

namespace TaskTracker.Infrastructure;

/// <summary>
/// Active Directory service for .NET Core.
/// Retrieves user info, manager info, and direct reports from AD.
/// Implements retry logic across multiple AD servers and in-memory caching.
/// </summary>
public class ADService
{
    private readonly string[] _adServerIPs;
    private readonly int _maxRetryAttempts;
    private readonly IMemoryCache _cache;
    private readonly ILogger<ADService> _logger;
    private readonly TimeSpan _cacheDuration = TimeSpan.FromHours(1);

    public ADService(IConfiguration configuration, IMemoryCache cache, ILogger<ADService> logger)
    {
        _adServerIPs = configuration.GetSection("ActiveDirectory:Servers").Get<string[]>()
                       ?? new[] { "yourdomain.com" };
        _maxRetryAttempts = Math.Min(_adServerIPs.Length, 3);
        _cache = cache;
        _logger = logger;
    }

    /// <summary>
    /// Gets user details and manager details from AD.
    /// Uses cache if available.
    /// </summary>
    public ADUserInfo? GetUserAndManagerDetails(string userName)
    {
        if (string.IsNullOrWhiteSpace(userName))
            return null;

        userName = NormalizeLanId(userName);
        var cacheKey = $"AD_User_{userName}";

        // Try cache first
        if (_cache.TryGetValue(cacheKey, out ADUserInfo? cached) && cached != null)
        {
            cached.IsFromCache = true;
            return cached;
        }

        // Retry across AD servers
        for (int i = 0; i < _maxRetryAttempts; i++)
        {
            try
            {
                var userInfo = FetchUserFromAD(_adServerIPs[i], userName);
                if (userInfo != null)
                {
                    userInfo.IsFromCache = false;
                    _cache.Set(cacheKey, userInfo, _cacheDuration);
                    return userInfo;
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "AD lookup failed on server {Server} for user {User}. Attempt {Attempt}/{Max}",
                    _adServerIPs[i], userName, i + 1, _maxRetryAttempts);
            }
        }

        return null;
    }

    /// <summary>
    /// Gets direct reports (Level-1 only) for a given user from AD.
    /// Returns list of ADUserInfo for each direct report.
    /// </summary>
    public List<ADUserInfo> GetDirectReports(string managerUserName)
    {
        if (string.IsNullOrWhiteSpace(managerUserName))
            return new List<ADUserInfo>();

        managerUserName = NormalizeLanId(managerUserName);
        var cacheKey = $"AD_DR_{managerUserName}";

        // Try cache first
        if (_cache.TryGetValue(cacheKey, out List<ADUserInfo>? cached) && cached != null)
            return cached;

        // Retry across AD servers
        for (int i = 0; i < _maxRetryAttempts; i++)
        {
            try
            {
                var reports = FetchDirectReportsFromAD(_adServerIPs[i], managerUserName);
                if (reports != null)
                {
                    _cache.Set(cacheKey, reports, _cacheDuration);
                    return reports;
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "AD direct reports lookup failed on server {Server} for manager {Manager}. Attempt {Attempt}/{Max}",
                    _adServerIPs[i], managerUserName, i + 1, _maxRetryAttempts);
            }
        }

        return new List<ADUserInfo>();
    }

    /// <summary>
    /// Validates credentials against Active Directory.
    /// </summary>
    public bool ValidateCredentials(string userName, string password)
    {
        userName = NormalizeLanId(userName);

        for (int i = 0; i < _maxRetryAttempts; i++)
        {
            try
            {
                using var context = new PrincipalContext(ContextType.Domain, _adServerIPs[i]);
                return context.ValidateCredentials(userName, password);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "AD credential validation failed on server {Server}. Attempt {Attempt}/{Max}",
                    _adServerIPs[i], i + 1, _maxRetryAttempts);
            }
        }

        return false;
    }

    /// <summary>
    /// Gets ALL reportees recursively (entire hierarchy tree).
    /// Used for Create Task assignee dropdown.
    /// </summary>
    public List<ADUserInfo> GetAllReporteesRecursive(string managerUserName)
    {
        if (string.IsNullOrWhiteSpace(managerUserName))
            return new List<ADUserInfo>();

        managerUserName = NormalizeLanId(managerUserName);
        var cacheKey = $"AD_TreeDR_{managerUserName}";

        // Try cache first
        if (_cache.TryGetValue(cacheKey, out List<ADUserInfo>? cached) && cached != null)
            return cached;

        var allReportees = new List<ADUserInfo>();
        var visited = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        try
        {
            FetchReporteesRecursive(managerUserName, allReportees, visited);
            if (allReportees.Count > 0)
                _cache.Set(cacheKey, allReportees, _cacheDuration);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "AD recursive reportee lookup failed for {Manager}", managerUserName);
        }

        return allReportees;
    }

    private void FetchReporteesRecursive(string managerLanId, List<ADUserInfo> result, HashSet<string> visited)
    {
        if (visited.Contains(managerLanId))
            return;

        visited.Add(managerLanId);

        var directReports = GetDirectReports(managerLanId);
        foreach (var dr in directReports)
        {
            if (!visited.Contains(dr.LanID))
            {
                result.Add(dr);
                // Recurse into this person's reports
                FetchReporteesRecursive(dr.LanID, result, visited);
            }
        }
    }

    /// <summary>
    /// Checks if user has direct reports in AD.
    /// </summary>
    public bool HasDirectReports(string userName)
    {
        var reports = GetDirectReports(userName);
        return reports.Count > 0;
    }

    // =============================================
    // PRIVATE METHODS
    // =============================================

    public ADUserInfo? FetchUserFromAD(string serverIP, string userName)
    {
        using var context = new PrincipalContext(ContextType.Domain, serverIP);
        var userPrincipal = UserPrincipal.FindByIdentity(context, IdentityType.SamAccountName, userName);

        if (userPrincipal == null)
            return null;

        var userEntry = userPrincipal.GetUnderlyingObject() as DirectoryEntry;
        if (userEntry == null)
            return null;

        var userInfo = new ADUserInfo
        {
            LanID = GetProperty(userEntry, "sAMAccountName"),
            Name = GetProperty(userEntry, "name"),
            Email = GetProperty(userEntry, "mail"),
            Designation = GetProperty(userEntry, "title"),
            EmployeeID = GetProperty(userEntry, "description"),
            Department = GetProperty(userEntry, "department"),
            Company = GetProperty(userEntry, "company")
        };

        // Get manager details
        var managerDN = userEntry.Properties["manager"]?.Value?.ToString();
        if (!string.IsNullOrEmpty(managerDN))
        {
            var managerPrincipal = UserPrincipal.FindByIdentity(context, IdentityType.DistinguishedName, managerDN);
            if (managerPrincipal != null)
            {
                var managerEntry = managerPrincipal.GetUnderlyingObject() as DirectoryEntry;
                if (managerEntry != null)
                {
                    userInfo.ManagerLanID = GetProperty(managerEntry, "sAMAccountName");
                    userInfo.ManagerName = GetProperty(managerEntry, "name");
                    userInfo.ManagerEmail = GetProperty(managerEntry, "mail");
                    userInfo.ManagerDesignation = GetProperty(managerEntry, "title");
                    userInfo.ManagerEmployeeID = GetProperty(managerEntry, "description");
                    userInfo.ManagerDepartment = GetProperty(managerEntry, "department");
                    userInfo.ManagerCompany = GetProperty(managerEntry, "company");
                }
            }
        }

        return userInfo;
    }

    private List<ADUserInfo> FetchDirectReportsFromAD(string serverIP, string managerUserName)
    {
        var reports = new List<ADUserInfo>();

        using var context = new PrincipalContext(ContextType.Domain, serverIP);
        var managerPrincipal = UserPrincipal.FindByIdentity(context, IdentityType.SamAccountName, managerUserName);

        if (managerPrincipal == null)
            return reports;

        var managerEntry = managerPrincipal.GetUnderlyingObject() as DirectoryEntry;
        if (managerEntry == null)
            return reports;

        var managerDN = managerEntry.Properties["distinguishedName"]?.Value?.ToString();
        if (string.IsNullOrEmpty(managerDN))
            return reports;

        // Search for all users whose "manager" attribute equals this manager's DN
        using var searcher = new DirectorySearcher(new DirectoryEntry($"LDAP://{serverIP}"))
        {
            Filter = $"(&(objectClass=user)(objectCategory=person)(manager={EscapeLdapFilter(managerDN)}))",
            PageSize = 1000
        };

        searcher.PropertiesToLoad.AddRange(new[]
        {
            "sAMAccountName", "name", "mail", "title",
            "description", "department", "company"
        });

        var results = searcher.FindAll();

        foreach (SearchResult result in results)
        {
            var entry = result.GetDirectoryEntry();
            reports.Add(new ADUserInfo
            {
                LanID = GetProperty(entry, "sAMAccountName"),
                Name = GetProperty(entry, "name"),
                Email = GetProperty(entry, "mail"),
                Designation = GetProperty(entry, "title"),
                EmployeeID = GetProperty(entry, "description"),
                Department = GetProperty(entry, "department"),
                Company = GetProperty(entry, "company")
            });
        }

        return reports.OrderBy(r => r.Name).ToList();
    }

    private static string GetProperty(DirectoryEntry entry, string propertyName)
    {
        if (entry.Properties.Contains(propertyName) && entry.Properties[propertyName].Value != null)
        {
            return entry.Properties[propertyName].Value?.ToString() ?? "";
        }
        return "";
    }

    private static string NormalizeLanId(string lanId)
    {
        if (string.IsNullOrWhiteSpace(lanId)) return "";
        if (lanId.Contains('\\')) return lanId.Split('\\').Last();
        if (lanId.Contains('/')) return lanId.Split('/').Last();
        return lanId.Trim();
    }

    private static string EscapeLdapFilter(string value)
    {
        return value
            .Replace("\\", "\\5c")
            .Replace("*", "\\2a")
            .Replace("(", "\\28")
            .Replace(")", "\\29")
            .Replace("\0", "\\00");
    }
}
