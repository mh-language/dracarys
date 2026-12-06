namespace Dracarys.Fakes.GitHub;

/// <summary>A pending fault, as GET /_control/faults returns it.</summary>
public sealed record FaultView(string Target, int Remaining, int? Status, int? DelayMs);

/// <summary>
/// Injected faults (F03-T08). A fault applies to the next <c>count</c> calls of its target and
/// answers <c>status</c> (503 by default), waits <c>delay_ms</c> and then goes on, or both.
/// Targets:
/// <list type="bullet">
/// <item><c>git-upload-pack</c> and <c>git-receive-pack</c>: the reference discovery
/// (GET info/refs?service=...) that starts each clone, fetch, ls-remote or push, so one fault
/// affects one git command;</item>
/// <item><c>"&lt;METHOD&gt; &lt;path&gt;"</c>: a REST call, by its path
/// (<c>POST /repos/fixtures/automations/pulls</c>) or by its route
/// (<c>POST /repos/{owner}/{repo}/pulls</c>).</item>
/// </list>
/// Faults are checked before authentication, and the oldest matching fault is used first.
/// </summary>
public sealed class FaultRegistry
{
    public const string UploadPack = "git-upload-pack";
    public const string ReceivePack = "git-receive-pack";

    sealed class Fault(string target, int remaining, int? status, int? delayMs)
    {
        public string Target { get; } = target;

        public int Remaining { get; set; } = remaining;

        public int? Status { get; } = status;

        public int? DelayMs { get; } = delayMs;
    }

    readonly Lock gate = new();
    readonly List<Fault> faults = [];

    public FaultView Add(string target, int count, int? status, int? delayMs)
    {
        var fault = new Fault(target, count, status ?? (delayMs is null ? StatusCodes.Status503ServiceUnavailable : null), delayMs);

        lock (gate)
        {
            faults.Add(fault);
            return View(fault);
        }
    }

    public IReadOnlyList<FaultView> All()
    {
        lock (gate)
        {
            return faults.Select(View).ToList();
        }
    }

    public void Clear()
    {
        lock (gate)
        {
            faults.Clear();
        }
    }

    /// <summary>Takes one call of the oldest fault whose target is one of <paramref name="targets"/>.</summary>
    public FaultView? Take(IReadOnlyCollection<string> targets)
    {
        lock (gate)
        {
            var fault = faults.FirstOrDefault(candidate => targets.Contains(candidate.Target, StringComparer.Ordinal));

            if (fault is null)
            {
                return null;
            }

            fault.Remaining--;

            if (fault.Remaining <= 0)
            {
                faults.Remove(fault);
            }

            return View(fault);
        }
    }

    /// <summary>The targets a request answers to.</summary>
    public static IReadOnlyCollection<string> TargetsOf(HttpContext context)
    {
        var request = context.Request;
        var path = request.Path.Value ?? "/";
        var targets = new List<string> { $"{request.Method} {path}" };

        if (HttpMethods.IsGet(request.Method) && path.EndsWith("/info/refs", StringComparison.Ordinal))
        {
            var service = request.Query["service"].ToString();

            if (service is UploadPack or ReceivePack)
            {
                targets.Add(service);
            }
        }

        if (context.GetEndpoint() is RouteEndpoint endpoint && endpoint.RoutePattern.RawText is { } pattern)
        {
            targets.Add($"{request.Method} {(pattern.StartsWith('/') ? pattern : "/" + pattern)}");
        }

        return targets;
    }

    /// <summary>The middleware: applies the fault of the request, if any, before anything else.</summary>
    public static async Task ApplyAsync(HttpContext context, RequestDelegate next)
    {
        var registry = context.RequestServices.GetRequiredService<FaultRegistry>();
        var fault = context.Request.Path.StartsWithSegments("/_control") ? null : registry.Take(TargetsOf(context));

        if (fault?.DelayMs is int delay)
        {
            await Task.Delay(delay, context.RequestAborted);
        }

        if (fault?.Status is int status)
        {
            context.Response.StatusCode = status;

            if (context.Request.Path.StartsWithSegments("/repos"))
            {
                await context.Response.WriteAsJsonAsync(new { message = $"Injected fault: HTTP {status}.", documentation_url = RestApi.DocumentationUrl });
            }
            else
            {
                context.Response.ContentType = "text/plain";
                await context.Response.WriteAsync($"Injected fault: HTTP {status}.\n");
            }

            return;
        }

        await next(context);
    }

    static FaultView View(Fault fault) => new(fault.Target, fault.Remaining, fault.Status, fault.DelayMs);
}
