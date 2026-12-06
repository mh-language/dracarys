// extract-orders: reference automation of the Dracarys test monorepo (AUTOMATION-CONTRACT.md).
// It reads the orders table of the target application for reference_date, sorts the orders
// by order_id and sums amount_cents (fixture "Extrair pedidos" of doc/fixtures-de-teste.md).
//
//   dotnet extract-orders.dll --dracarys-parameters <file.json> --dracarys-result <file.json>

return await Contract.RunAsync(args, Orders.ExtractAsync);
