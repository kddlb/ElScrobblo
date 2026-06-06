using Windows.Security.Credentials;

namespace ElScrobblo.Scrobbling;

public sealed class LastFmSessionStore
{
    private const string Resource = "ElScrobblo.LastFm";
    private const string UserName = "SessionKey";

    private readonly PasswordVault _vault = new();

    public bool HasSession() => TryGetSessionKey() is not null;

    public string? TryGetSessionKey()
    {
        try
        {
            var credential = _vault.Retrieve(Resource, UserName);
            credential.RetrievePassword();
            return string.IsNullOrWhiteSpace(credential.Password) ? null : credential.Password;
        }
        catch
        {
            return null;
        }
    }

    public void SaveSessionKey(string sessionKey)
    {
        ClearSession();
        _vault.Add(new PasswordCredential(Resource, UserName, sessionKey));
    }

    public bool ClearSession()
    {
        var removed = false;

        try
        {
            var credentials = _vault.FindAllByResource(Resource);
            foreach (var credential in credentials)
            {
                _vault.Remove(credential);
                removed = true;
            }
        }
        catch
        {
            return false;
        }

        return removed;
    }
}
