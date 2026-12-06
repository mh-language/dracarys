// F00-T09: terceiro consumidor, em .NET com Microsoft.Data.Sqlite, no mesmo banco WAL.
using Microsoft.Data.Sqlite;

var banco = args[0];
var nome = args.Length > 1 ? args[1] : "dotnet";
using var conexao = new SqliteConnection($"Data Source={banco}");
conexao.Open();
var reservados = 0;
var ocupado = 0;
while (true)
{
    try
    {
        using var reserva = conexao.CreateCommand();
        reserva.CommandText = "UPDATE item SET status = 'reservado', consumidor = $c WHERE id IN (SELECT id FROM item WHERE status = 'pendente' ORDER BY id LIMIT 1) RETURNING id";
        reserva.Parameters.AddWithValue("$c", nome);
        var id = reserva.ExecuteScalar();
        if (id is null) break;
        using var entrega = conexao.CreateCommand();
        entrega.CommandText = "INSERT INTO entrega (item_id, consumidor) VALUES ($i, $c)";
        entrega.Parameters.AddWithValue("$i", id);
        entrega.Parameters.AddWithValue("$c", nome);
        entrega.ExecuteNonQuery();
        reservados++;
    }
    catch (SqliteException e) when (e.SqliteErrorCode == 5)
    {
        ocupado++;
        Console.Error.WriteLine($"SQLITE_BUSY: {e.Message}");
    }
}
Console.WriteLine($"{nome}: reservados={reservados} busy={ocupado}");
