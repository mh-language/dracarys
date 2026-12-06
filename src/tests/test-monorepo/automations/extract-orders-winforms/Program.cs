// extract-orders-winforms: Windows Forms reference automation of the Dracarys test monorepo
// (AUTOMATION-CONTRACT.md). It reads the orders grid of the Windows Forms test screen through
// UI Automation, selects the rows of reference_date, sorts them by order_id and sums
// amount_cents (fixture "Extrair pedidos" of doc/fixtures-de-teste.md). Elsewhere it is only
// compiled, against the .NET Framework 4.8 reference assemblies; Phase 11 (F11-T05) runs and
// homologates it on Windows.
//
//   extract-orders-winforms.exe --dracarys-parameters <file.json> --dracarys-result <file.json>

using System;

internal static class Program
{
    [STAThread]
    private static int Main(string[] args) => Contract.Run(args, OrdersGrid.Extract);
}
