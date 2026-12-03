using System;
using Npgsql;

var connString = "Host=127.0.0.1;Port=5432;Database=somtumzing;Username=somtumzing_app;Password=0934A9C1738E8304078C32934D7FB48663976A2F36C09A9D77B7C5DA687E6ADF";

await using var conn = new NpgsqlConnection(connString);
await conn.OpenAsync();

var sql = File.ReadAllText(@"D:\bbssweb\somtumzing-backend\seed_chaos_events.sql");

await using var cmd = new NpgsqlCommand(sql, conn);
await cmd.ExecuteNonQueryAsync();

Console.WriteLine("Seeded chaos events.");

await using (var verify = new NpgsqlCommand("SELECT \"EventKey\", \"DisplayName\" FROM \"ChaosEventDefinitions\" ORDER BY \"EventKey\";", conn))
{
    await using var reader = await verify.ExecuteReaderAsync();
    while (await reader.ReadAsync())
        Console.WriteLine($"  {reader.GetString(0)}: {reader.GetString(1)}");
}