using System.DirectoryServices;

namespace TaskTracker.Infrastructure;

public class ActiveDirectoryAuthenticator
{
    private readonly string _ldapPath;

    public ActiveDirectoryAuthenticator(IConfiguration configuration)
    {
        _ldapPath = configuration["LdapSettings:LdapPath"]
            ?? throw new InvalidOperationException("LDAP path not configured.");
    }

    public bool ValidateCredentials(string lanId, string password)
    {
        try
        {
            using var entry = new DirectoryEntry(_ldapPath, lanId, password);
            using var searcher = new DirectorySearcher(entry);
            searcher.Filter = $"(sAMAccountName={lanId})";
            var result = searcher.FindOne();
            return result != null;
        }
        catch
        {
            return false;
        }
    }
}
