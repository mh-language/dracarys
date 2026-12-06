namespace Dracarys.Fakes.AiProvider;

/// <summary>
/// The answer of the fixture api-success (doc/fixtures-de-teste.md, "Correção candidata e dublês
/// de IA"): the summary and the diff that turns Selectors.cs of version A into version B. The
/// container image has no access to doc/, so the diff is copied here; FakeAiProviderTests checks
/// that it is the diff of the fixture.
/// </summary>
public static class FixturePatch
{
    public const string Summary = "Accept both selectors";

    public const string Diff = """
        diff --git a/automations/extract-orders/Selectors.cs b/automations/extract-orders/Selectors.cs
        --- a/automations/extract-orders/Selectors.cs
        +++ b/automations/extract-orders/Selectors.cs
        @@ -1,4 +1,4 @@
         internal static class Selectors
         {
        -    internal static bool IsOrdersGrid(string id) => id == "orders";
        +    internal static bool IsOrdersGrid(string id) => id == "orders" || id == "orders-v2";
         }

        """;
}
