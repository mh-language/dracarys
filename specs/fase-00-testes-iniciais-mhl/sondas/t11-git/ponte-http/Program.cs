// F00-T11: ponte HTTP mínima para `git http-backend` (smart HTTP), com Basic auth.
// Uso: dotnet build -c Release -o $TMP/ponte && PONTE_RAIZ=<dir com repos bare> PONTE_TOKEN=<token> dotnet $TMP/ponte/ponte-http.dll --urls http://127.0.0.1:18720
using System.Diagnostics;
using System.Text;

var app = WebApplication.CreateBuilder(args).Build();
var raiz = Environment.GetEnvironmentVariable("PONTE_RAIZ") ?? throw new InvalidOperationException("PONTE_RAIZ");
var token = Environment.GetEnvironmentVariable("PONTE_TOKEN") ?? throw new InvalidOperationException("PONTE_TOKEN");

app.Map("/{**caminho}", async (HttpContext ctx) =>
{
    var auth = ctx.Request.Headers.Authorization.ToString();
    var esperado = "Basic " + Convert.ToBase64String(Encoding.UTF8.GetBytes($"x-access-token:{token}"));
    if (auth != esperado)
    {
        ctx.Response.StatusCode = 401;
        ctx.Response.Headers.WWWAuthenticate = "Basic realm=\"ponte\"";
        return;
    }

    var psi = new ProcessStartInfo("git", "http-backend")
    {
        RedirectStandardInput = true,
        RedirectStandardOutput = true,
        RedirectStandardError = true,
    };
    var env = psi.Environment;
    env["GIT_PROJECT_ROOT"] = raiz;
    env["GIT_HTTP_EXPORT_ALL"] = "1";
    env["REQUEST_METHOD"] = ctx.Request.Method;
    env["PATH_INFO"] = ctx.Request.Path.Value ?? "/";
    env["QUERY_STRING"] = ctx.Request.QueryString.HasValue ? ctx.Request.QueryString.Value![1..] : "";
    env["CONTENT_TYPE"] = ctx.Request.ContentType ?? "";
    env["REMOTE_USER"] = "x-access-token";
    env["REMOTE_ADDR"] = ctx.Connection.RemoteIpAddress?.ToString() ?? "";
    env["HTTP_CONTENT_ENCODING"] = ctx.Request.Headers.ContentEncoding.ToString();
    env["GIT_PROTOCOL"] = ctx.Request.Headers["Git-Protocol"].ToString();

    using var git = Process.Start(psi)!;
    var entrada = ctx.Request.Body.CopyToAsync(git.StandardInput.BaseStream)
        .ContinueWith(_ => git.StandardInput.Close());
    var erros = git.StandardError.ReadToEndAsync();
    var saida = git.StandardOutput.BaseStream;

    // Cabeçalhos CGI até a linha em branco.
    var linha = new List<byte>();
    while (true)
    {
        var b = saida.ReadByte();
        if (b < 0) break;
        if (b == '\n')
        {
            var texto = Encoding.ASCII.GetString(linha.ToArray()).TrimEnd('\r');
            linha.Clear();
            if (texto.Length == 0) break;
            var i = texto.IndexOf(':');
            var nome = texto[..i];
            var valor = texto[(i + 1)..].Trim();
            if (nome.Equals("Status", StringComparison.OrdinalIgnoreCase))
                ctx.Response.StatusCode = int.Parse(valor.Split(' ')[0]);
            else
                ctx.Response.Headers[nome] = valor;
            continue;
        }
        linha.Add((byte)b);
    }
    await saida.CopyToAsync(ctx.Response.Body);
    await entrada;
    await git.WaitForExitAsync();
    var e = await erros;
    if (e.Length > 0) Console.Error.WriteLine(e);
});

app.Run();
