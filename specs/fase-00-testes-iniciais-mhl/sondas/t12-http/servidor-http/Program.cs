// F00-T12: respostas para medir o http.* do MHL.
var app = WebApplication.CreateBuilder(args).Build();

app.MapPost("/problema", () => Results.Problem(
    statusCode: 409, title: "Conflito de idempotência",
    extensions: new Dictionary<string, object?> { ["codigo"] = "CONFLITO_IDEMPOTENCIA" }));

app.MapPost("/criado", (HttpContext ctx) =>
{
    ctx.Response.Headers["X-Dracarys-Teste"] = "Valor";
    return Results.Created("/comandos/123", new { id = 123, status = "pendente" });
});

app.MapGet("/lento", async (int ms) => { await Task.Delay(ms); return Results.Ok(new { ms }); });
app.MapGet("/texto", () => Results.Text("só texto", "text/plain"));
app.MapGet("/json-invalido", () => Results.Text("{nao e json", "application/json"));
app.MapGet("/redireciona", () => Results.Redirect("/texto"));
app.MapGet("/vazio", () => Results.NoContent());

app.Run();
