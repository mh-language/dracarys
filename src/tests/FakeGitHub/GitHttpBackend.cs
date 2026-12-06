using System.Diagnostics;
using System.Text;
using Microsoft.AspNetCore.Http.Features;

namespace Dracarys.Fakes.GitHub;

/// <summary>
/// Git smart HTTP (F03-T07): each request runs git http-backend as CGI over
/// FAKE_GITHUB_REPOS_DIR, for /&lt;owner&gt;/&lt;repo&gt;[.git]/info/refs, /git-upload-pack and
/// /git-receive-pack. Clone, fetch and ls-remote need contents:read; push needs contents:write.
/// The credential is Basic, with the token as password (user x-access-token); without it the
/// answer is 401 with WWW-Authenticate, so git asks its credential helper.
/// </summary>
public static class GitHttpBackend
{
    public static void Map(IEndpointRouteBuilder app)
    {
        app.MapGet("/{owner}/{repo}/info/refs", HandleAsync);
        app.MapPost("/{owner}/{repo}/git-upload-pack", HandleAsync);
        app.MapPost("/{owner}/{repo}/git-receive-pack", HandleAsync);
    }

    static async Task HandleAsync(HttpContext context, string owner, string repo, GitRepositories repositories, TokenRegistry tokens, ILoggerFactory loggers)
    {
        var name = GitRepositories.NameOf(repo);

        if (!repositories.Exists(owner, name))
        {
            await PlainAsync(context, StatusCodes.Status404NotFound, "Repository not found.");
            return;
        }

        var write = context.Request.Path.Value!.EndsWith("/git-receive-pack", StringComparison.Ordinal)
            || context.Request.Query["service"] == FaultRegistry.ReceivePack;
        var grant = tokens.Find(TokenRegistry.TokenOf(context.Request));

        if (grant is null)
        {
            context.Response.Headers.WWWAuthenticate = "Basic realm=\"GitHub\"";
            await PlainAsync(context, StatusCodes.Status401Unauthorized, "Invalid username or token.");
            return;
        }

        if (!TokenRegistry.Allows(grant, write ? Permission.ContentsWrite : Permission.ContentsRead))
        {
            await PlainAsync(context, StatusCodes.Status403Forbidden, $"Permission to {owner}/{name}.git denied to {grant.Login}.");
            return;
        }

        if (context.Features.Get<IHttpMaxRequestBodySizeFeature>() is { IsReadOnly: false } limit)
        {
            limit.MaxRequestBodySize = null;
        }

        await RunBackendAsync(context, repositories, owner, name, grant.Login, loggers.CreateLogger(typeof(GitHttpBackend)));
    }

    static async Task RunBackendAsync(HttpContext context, GitRepositories repositories, string owner, string name, string login, ILogger logger)
    {
        var request = context.Request;
        var service = request.Path.Value![(request.Path.Value!.LastIndexOf('/') + 1)..];
        var start = repositories.StartInfo(repositories.Root, ["http-backend"]);
        var environment = start.Environment;

        environment["GIT_PROJECT_ROOT"] = repositories.Root;
        environment["GIT_HTTP_EXPORT_ALL"] = "1";
        environment["GATEWAY_INTERFACE"] = "CGI/1.1";
        environment["SERVER_PROTOCOL"] = request.Protocol;
        environment["REQUEST_METHOD"] = request.Method;
        environment["PATH_INFO"] = service == "refs" ? $"/{owner}/{name}.git/info/refs" : $"/{owner}/{name}.git/{service}";
        environment["QUERY_STRING"] = request.QueryString.HasValue ? request.QueryString.Value![1..] : "";
        environment["CONTENT_TYPE"] = request.ContentType ?? "";
        environment["REMOTE_USER"] = login;
        environment["REMOTE_ADDR"] = context.Connection.RemoteIpAddress?.ToString() ?? "";

        if (request.ContentLength is long length)
        {
            environment["CONTENT_LENGTH"] = length.ToString(System.Globalization.CultureInfo.InvariantCulture);
        }

        if (request.Headers.ContentEncoding.Count > 0)
        {
            environment["HTTP_CONTENT_ENCODING"] = request.Headers.ContentEncoding.ToString();
        }

        if (request.Headers.TryGetValue("Git-Protocol", out var protocol))
        {
            environment["HTTP_GIT_PROTOCOL"] = protocol.ToString();
        }

        using var git = Process.Start(start) ?? throw new InvalidOperationException("git http-backend did not start.");
        var aborted = context.RequestAborted;
        var input = CopyInputAsync(request.Body, git.StandardInput.BaseStream, aborted);
        var errors = git.StandardError.ReadToEndAsync(aborted);

        try
        {
            var output = git.StandardOutput.BaseStream;
            await ReadHeadersAsync(output, context.Response, aborted);
            await output.CopyToAsync(context.Response.Body, aborted);
            await input;
            await git.WaitForExitAsync(aborted);
        }
        catch (OperationCanceledException) when (aborted.IsCancellationRequested)
        {
            git.Kill(entireProcessTree: true);
            return;
        }

        var stderr = await errors;

        if (stderr.Length > 0)
        {
            logger.LogInformation("git http-backend {Service} {Owner}/{Name}: {Stderr}", service, owner, name, stderr.Trim());
        }
    }

    static async Task CopyInputAsync(Stream body, Stream stdin, CancellationToken aborted)
    {
        try
        {
            await body.CopyToAsync(stdin, aborted);
        }
        catch (IOException)
        {
            // git http-backend may close its input before reading all of it, as for a GET.
        }
        finally
        {
            try
            {
                stdin.Close();
            }
            catch (IOException)
            {
                // Already closed by the other side.
            }
        }
    }

    // The CGI headers, up to the blank line: Status becomes the status code; the others are copied.
    static async Task ReadHeadersAsync(Stream output, HttpResponse response, CancellationToken aborted)
    {
        var line = new List<byte>();
        var buffer = new byte[1];

        while (await output.ReadAsync(buffer, aborted) == 1)
        {
            if (buffer[0] != (byte)'\n')
            {
                line.Add(buffer[0]);
                continue;
            }

            var text = Encoding.ASCII.GetString(line.ToArray()).TrimEnd('\r');
            line.Clear();

            if (text.Length == 0)
            {
                return;
            }

            var colon = text.IndexOf(':');

            if (colon <= 0)
            {
                continue;
            }

            var name = text[..colon].Trim();
            var value = text[(colon + 1)..].Trim();

            if (name.Equals("Status", StringComparison.OrdinalIgnoreCase))
            {
                response.StatusCode = int.Parse(value.Split(' ')[0], System.Globalization.CultureInfo.InvariantCulture);
            }
            else if (!name.Equals("Content-Length", StringComparison.OrdinalIgnoreCase))
            {
                response.Headers[name] = value;
            }
        }
    }

    static async Task PlainAsync(HttpContext context, int status, string message)
    {
        context.Response.StatusCode = status;
        context.Response.ContentType = "text/plain";
        await context.Response.WriteAsync(message + "\n");
    }
}
