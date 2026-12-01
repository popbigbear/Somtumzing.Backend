using System;
using Npgsql;

var connString = "Host=127.0.0.1;Port=5432;Database=somtumzing;Username=somtumzing_app;Password=0934A9C1738E8304078C32934D7FB48663976A2F36C09A9D77B7C5DA687E6ADF";

await using var conn = new NpgsqlConnection(connString);
await conn.OpenAsync();

// Check ClaimedDays column
await using (var cmd = new NpgsqlCommand(
    "SELECT column_name, data_type FROM information_schema.columns WHERE table_name = 'PlayerDailyRewards' AND column_name = 'ClaimedDays';", 
    conn))
{
    await using var reader = await cmd.ExecuteReaderAsync();
    if (await reader.ReadAsync())
    {
        Console.WriteLine($"ClaimedDays column: {reader.GetString(0)} ({reader.GetString(1)})");
    }
    else
    {
        Console.WriteLine("ClaimedDays column NOT FOUND");
    }
}

// Check DailyRewardClaims table
await using (var cmd = new NpgsqlCommand(
    "SELECT table_name FROM information_schema.tables WHERE table_name = 'DailyRewardClaims';", 
    conn))
{
    await using var reader = await cmd.ExecuteReaderAsync();
    if (await reader.ReadAsync())
    {
        Console.WriteLine($"DailyRewardClaims table: EXISTS");
    }
    else
    {
        Console.WriteLine("DailyRewardClaims table NOT FOUND");
    }
}

// Check migration history
await using (var cmd = new NpgsqlCommand(
    "SELECT \"MigrationId\" FROM \"__EFMigrationsHistory\" WHERE \"MigrationId\" LIKE '%DailyReward%';", 
    conn))
{
    await using var reader = await cmd.ExecuteReaderAsync();
    while (await reader.ReadAsync())
    {
        Console.WriteLine($"Migration applied: {reader.GetString(0)}");
    }
}

Console.WriteLine("Verification complete!");