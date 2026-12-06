// extract-orders-audit: second Console reference automation of the Dracarys test monorepo
// (AUTOMATION-CONTRACT.md), with the same data and the same logic as extract-orders. The
// fixtures register it to test the filter of enabled automations; its Selectors.cs stays at
// version A, because commit B only changes automations/extract-orders/Selectors.cs.
//
//   dotnet extract-orders-audit.dll --dracarys-parameters <file.json> --dracarys-result <file.json>

return await Contract.RunAsync(args, Orders.ExtractAsync);
