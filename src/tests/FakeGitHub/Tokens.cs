using System.Text;

namespace Dracarys.Fakes.GitHub;

/// <summary>What an operation needs from the token.</summary>
public enum Permission
{
    Issues,
    Pulls,
    ContentsRead,
    ContentsWrite,
    ReleasesRead,
    ReleasesWrite,
}

/// <summary>A token of the fake: the login it acts as and its scopes.</summary>
public sealed record TokenGrant(string Token, string Login, IReadOnlyList<string> Scopes);

/// <summary>
/// The scoped tokens (F03-T08). Scopes: issues (issues, comments and labels), pulls,
/// contents:read (clone, fetch, git refs and reading releases), contents:write (contents:read and
/// push) and releases (creating and reading releases). An operation outside the scopes answers 403.
/// </summary>
public sealed class TokenRegistry
{
    public const string Issues = "issues";
    public const string Pulls = "pulls";
    public const string ContentsRead = "contents:read";
    public const string ContentsWrite = "contents:write";
    public const string Releases = "releases";

    public static IReadOnlyList<string> KnownScopes { get; } = [Issues, Pulls, ContentsRead, ContentsWrite, Releases];

    /// <summary>One token per agent, with the minimal permissions of doc/solucao.md.</summary>
    public static IReadOnlyList<TokenGrant> Defaults { get; } =
    [
        new("token-drogon", "drogon", [Issues]),
        new("token-raven", "raven", [ContentsRead, Pulls]),
        new("token-gendry", "gendry", [Issues, ContentsWrite]),
        new("token-samwell", "samwell", [ContentsWrite, Releases]),
    ];

    readonly Lock gate = new();
    readonly Dictionary<string, TokenGrant> grants = new(StringComparer.Ordinal);

    public TokenRegistry() => Reset();

    public void Reset()
    {
        lock (gate)
        {
            grants.Clear();

            foreach (var grant in Defaults)
            {
                grants[grant.Token] = grant;
            }
        }
    }

    public void Set(TokenGrant grant)
    {
        lock (gate)
        {
            grants[grant.Token] = grant;
        }
    }

    public IReadOnlyList<TokenGrant> All()
    {
        lock (gate)
        {
            return grants.Values.OrderBy(grant => grant.Token, StringComparer.Ordinal).ToList();
        }
    }

    public TokenGrant? Find(string? token)
    {
        if (string.IsNullOrEmpty(token))
        {
            return null;
        }

        lock (gate)
        {
            return grants.GetValueOrDefault(token);
        }
    }

    public static bool Allows(TokenGrant grant, Permission permission)
    {
        bool Has(string scope) => grant.Scopes.Contains(scope, StringComparer.Ordinal);

        return permission switch
        {
            Permission.Issues => Has(Issues),
            Permission.Pulls => Has(Pulls),
            Permission.ContentsRead => Has(ContentsRead) || Has(ContentsWrite),
            Permission.ContentsWrite => Has(ContentsWrite),
            Permission.ReleasesRead => Has(Releases) || Has(ContentsRead) || Has(ContentsWrite),
            Permission.ReleasesWrite => Has(Releases),
            _ => false,
        };
    }

    /// <summary>
    /// The token of a request: Authorization "Bearer &lt;token&gt;" or "token &lt;token&gt;" (REST),
    /// or Basic with the token as password (git, user x-access-token).
    /// </summary>
    public static string? TokenOf(HttpRequest request)
    {
        var header = request.Headers.Authorization.ToString().Trim();
        var space = header.IndexOf(' ');

        if (space <= 0)
        {
            return null;
        }

        var scheme = header[..space];
        var value = header[(space + 1)..].Trim();

        if (scheme.Equals("Bearer", StringComparison.OrdinalIgnoreCase) || scheme.Equals("token", StringComparison.OrdinalIgnoreCase))
        {
            return value;
        }

        if (!scheme.Equals("Basic", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        try
        {
            var pair = Encoding.UTF8.GetString(Convert.FromBase64String(value));
            var colon = pair.IndexOf(':');
            return colon < 0 ? pair : pair[(colon + 1)..] is { Length: > 0 } password ? password : pair[..colon];
        }
        catch (FormatException)
        {
            return null;
        }
    }
}
