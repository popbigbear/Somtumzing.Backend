using Microsoft.EntityFrameworkCore;
using Somtumzing.Backend.Api.Models;
using System.Collections.Generic;

namespace Somtumzing.Backend.Api.Data;

public static class PlayerUpgradeExtensions
{
    /// <summary>
    /// ดึงระดับอัปเกรดของผู้เล่นเป็น Dictionary keyed ด้วย UpgradeKey
    /// และรับรองว่าคีย์ที่เกี่ยวข้องกับระบบโขลก (pounding) มีอยู่เสมอสำหรับไคลเอนต์
    /// </summary>
    public static async Task<Dictionary<string, int>> GetPlayerUpgradeLevelsAsync(
        this GameDbContext db,
        Guid playerPk,
        CancellationToken cancellationToken = default)
    {
        var upgrades = await db.PlayerUpgrades
            .AsNoTracking()
            .Include(pu => pu.Upgrade)
            .Where(pu => pu.PlayerPK == playerPk && pu.Upgrade != null)
            .ToDictionaryAsync(pu => pu.Upgrade!.UpgradeKey, pu => pu.Level, cancellationToken);

        // brass_mortar = ครกทองเหลือง (ลดเวลาโขลก), turbo_wheels = การ์ดเร็ว (ลดเวลาโขลก)
        if (!upgrades.ContainsKey("brass_mortar"))
            upgrades["brass_mortar"] = 0;
        if (!upgrades.ContainsKey("turbo_wheels"))
            upgrades["turbo_wheels"] = 0;

        return upgrades;
    }
}
