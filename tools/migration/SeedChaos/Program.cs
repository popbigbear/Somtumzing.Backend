using System;
using Npgsql;

var connString = "Host=127.0.0.1;Port=5432;Database=somtumzing;Username=somtumzing_app;Password=0934A9C1738E8304078C32934D7FB48663976A2F36C09A9D77B7C5DA687E6ADF";

await using var conn = new NpgsqlConnection(connString);
await conn.OpenAsync();

var events = new (string key, string name, string trigger, decimal window, string actions, string fail, string active)[]
{
    ("TESSAKIT_MOVE_SHOP", "เทศกิจมาให้ย้ายร้าน", "{\"type\":\"customer_count\",\"interval\":8,\"chance\":0.3}", 15.0m, "[\"move_shop\",\"pay_fee\"]", "{\"coins\":-100,\"reputation\":-5}", "{\"customer_patience\":0.7}"),
    ("PAOTUNG_VISIT", "ป่าตุงมาเยี่ยม ต้องสแกน", "{\"type\":\"customer_count\",\"interval\":5,\"chance\":0.25}", 10.0m, "[\"scan\",\"ignore\"]", "{\"coins\":-50,\"energy\":-1}", "{\"bonus_coins\":100}"),
    ("IMPATIENT_CUSTOMER", "ลูกค้าร้อนใจ ต้องรีบเสิร์ฟ", "{\"type\":\"probability\",\"chance\":0.2}", 8.0m, "[\"serve_fast\",\"give_discount\"]", "{\"coins\":-30,\"reputation\":-3}", "{\"coin_multiplier\":2}"),
    ("INGREDIENT_SHORTAGE", "วัตถุดิบหมด! ต้องไปตลาด", "{\"type\":\"time\",\"after_seconds\":45}", 20.0m, "[\"go_market\",\"use_substitute\"]", "{\"coins\":-40,\"reputation\":-5}", "{\"serve_speed\":0.5}"),
    ("POWER_OUTAGE", "ไฟดับ! ต้องใช้เครื่องปั่นสำรอง", "{\"type\":\"customer_count\",\"interval\":12,\"chance\":0.15}", 12.0m, "[\"use_generator\",\"wait\"]", "{\"coins\":-60,\"energy\":-2}", "{\"customer_patience\":0.5}"),
    ("HEALTH_INSPECTION", "เจ้าหน้าที่ตรวจสุขอนามัย", "{\"type\":\"time\",\"after_seconds\":60}", 15.0m, "[\"show_license\",\"clean_fast\"]", "{\"coins\":-80,\"reputation\":-10}", "{\"coin_multiplier\":1.5}"),
    ("VIP_CUSTOMER", "ลูกค้า VIP มาใช้บริการ", "{\"type\":\"probability\",\"chance\":0.1}", 10.0m, "[\"serve_vip\",\"give_free\"]", "{\"coins\":-50,\"reputation\":-8}", "{\"bonus_coins\":200,\"coin_multiplier\":2}"),
    ("HEAVY_RAIN", "ฝนตกหนัก ลูกค้าลดลง", "{\"type\":\"time\",\"after_seconds\":90}", 10.0m, "[\"offer_delivery\",\"close_early\"]", "{\"coins\":-30,\"reputation\":-2}", "{\"customer_spawn_rate\":0.5}"),
};

foreach (var ev in events)
{
    await using var cmd = new NpgsqlCommand(
        @"INSERT INTO ""ChaosEventDefinitions"" (""PK"", ""Code"", ""Status"", ""EventKey"", ""DisplayName"", ""TriggerConfig"", ""ResponseWindowSeconds"", ""AllowedActions"", ""FailureEffects"", ""ActiveEffects"", ""RulesetKey"", ""CreatedDate"", ""UpdatedDate"")
        VALUES (@pk, @code, 'PUBLISHED', @key, @name, @trigger::jsonb, @window, @actions::jsonb, @fail::jsonb, @active::jsonb, 'DEFAULT', NOW(), NOW())
        ON CONFLICT (""RulesetKey"", ""EventKey"") DO NOTHING;", conn))
    {
        cmd.Parameters.AddWithValue("pk", Guid.NewGuid());
        cmd.Parameters.AddWithValue("code", $"CHAOS_{ev.key}");
        cmd.Parameters.AddWithValue("key", ev.key);
        cmd.Parameters.AddWithValue("name", ev.name);
        cmd.Parameters.AddWithValue("trigger", ev.trigger);
        cmd.Parameters.AddWithValue("window", ev.window);
        cmd.Parameters.AddWithValue("actions", ev.actions);
        cmd.Parameters.AddWithValue("fail", ev.fail);
        cmd.Parameters.AddWithValue("active", ev.active);
        await cmd.ExecuteNonQueryAsync();
    }
}

Console.WriteLine("Seeded 8 chaos events.");

await using (var cmd = new NpgsqlCommand("SELECT \"EventKey\", \"DisplayName\" FROM \"ChaosEventDefinitions\" ORDER BY \"EventKey\";", conn))
{
    await using var reader = await cmd.ExecuteReaderAsync();
    while (await reader.ReadAsync())
        Console.WriteLine($"  {reader.GetString(0)}: {reader.GetString(1)}");
}