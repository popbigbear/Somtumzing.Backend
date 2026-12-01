using System;
using System.Data.Common;
using Microsoft.Data.SqlClient;
using Npgsql;

var connString = "Host=127.0.0.1;Port=5432;Database=somtumzing;Username=somtumzing_app;Password=0934A9C1738E8304078C32934D7FB48663976A2F36C09A9D77B7C5DA687E6ADF";

await using var conn = new NpgsqlConnection(connString);
await conn.OpenAsync();

// Mark previous migration as applied
await using (var cmd = new NpgsqlCommand(
    "INSERT INTO \"__EFMigrationsHistory\" (\"MigrationId\", \"ProductVersion\") VALUES ('20261119005444_FixPlayerUpgradeRelations', '10.0.4') ON CONFLICT DO NOTHING;", 
    conn))
{
    await cmd.ExecuteNonQueryAsync();
    Console.WriteLine("Marked FixPlayerUpgradeRelations as applied");
}

// Add ClaimedDays column if not exists
await using (var cmd = new NpgsqlCommand(
    "ALTER TABLE \"PlayerDailyRewards\" ADD COLUMN IF NOT EXISTS \"ClaimedDays\" text NOT NULL DEFAULT '[]';", 
    conn))
{
    await cmd.ExecuteNonQueryAsync();
    Console.WriteLine("Added ClaimedDays column");
}

// Create DailyRewardClaims table if not exists
await using (var cmd = new NpgsqlCommand(
    @"CREATE TABLE IF NOT EXISTS ""DailyRewardClaims"" (
        ""PK"" uuid NOT NULL DEFAULT (gen_random_uuid()),
        ""Code"" character varying(40) NOT NULL,
        ""CreatedDate"" timestamp with time zone NOT NULL DEFAULT (CURRENT_TIMESTAMP),
        ""CreatedBy"" uuid,
        ""UpdatedDate"" timestamp with time zone NOT NULL DEFAULT (CURRENT_TIMESTAMP),
        ""UpdatedBy"" uuid,
        ""Status"" character varying(24) NOT NULL DEFAULT 'ACTIVE',
        ""PlayerPK"" uuid NOT NULL,
        ""Day"" integer NOT NULL,
        ""Coins"" integer NOT NULL,
        ""Streak"" integer NOT NULL,
        CONSTRAINT ""PK_DailyRewardClaims"" PRIMARY KEY (""PK""),
        CONSTRAINT ""CK_DailyRewardClaims_Status"" CHECK (""Status"" IN ('ACTIVE')),
        CONSTRAINT ""FK_DailyRewardClaims_Users_CreatedBy"" FOREIGN KEY (""CreatedBy"") REFERENCES ""Users"" (""Id"") ON DELETE RESTRICT,
        CONSTRAINT ""FK_DailyRewardClaims_Users_PlayerPK"" FOREIGN KEY (""PlayerPK"") REFERENCES ""Users"" (""Id"") ON DELETE RESTRICT,
        CONSTRAINT ""FK_DailyRewardClaims_Users_UpdatedBy"" FOREIGN KEY (""UpdatedBy"") REFERENCES ""Users"" (""Id"") ON DELETE RESTRICT
    );", 
    conn))
{
    await cmd.ExecuteNonQueryAsync();
    Console.WriteLine("Created DailyRewardClaims table");
}

// Create unique index on PlayerPK, Day
await using (var cmd = new NpgsqlCommand(
    @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_DailyRewardClaims_PlayerPK_Day"" ON ""DailyRewardClaims"" (""PlayerPK"", ""Day"");", 
    conn))
{
    await cmd.ExecuteNonQueryAsync();
    Console.WriteLine("Created index on PlayerPK, Day");
}

// Create unique index on Code
await using (var cmd = new NpgsqlCommand(
    @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_DailyRewardClaims_Code"" ON ""DailyRewardClaims"" (""Code"");", 
    conn))
{
    await cmd.ExecuteNonQueryAsync();
    Console.WriteLine("Created index on Code");
}

// Mark new migration as applied
await using (var cmd = new NpgsqlCommand(
    "INSERT INTO \"__EFMigrationsHistory\" (\"MigrationId\", \"ProductVersion\") VALUES ('20261201084903_AddDailyRewardClaimsAndClaimedDays', '10.0.4') ON CONFLICT DO NOTHING;", 
    conn))
{
    await cmd.ExecuteNonQueryAsync();
    Console.WriteLine("Marked AddDailyRewardClaimsAndClaimedDays as applied");
}

Console.WriteLine("Done!");