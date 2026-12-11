-- Seed sample PlayerUpgrades data for testing
-- Run this AFTER seed_upgrades.sql and after creating test players
-- This gives players some starting upgrades for testing

-- ============================================
-- Sample PlayerUpgrades for test players
-- Gives level 1-2 on some basic upgrades to test the system
-- ============================================

-- Option 1: For a specific player (replace UUID)
-- INSERT INTO public."PlayerUpgrades" ("PlayerPK", "UpgradePK", "Level", "Code", "Status", "CreatedDate", "UpdatedDate", "PurchasedDate")
-- SELECT 'REPLACE_WITH_PLAYER_UUID'::uuid, u."PK", 
--     CASE u."UpgradeKey"
--         WHEN 'mortar_level_1' THEN 2
--         WHEN 'stove_level_1' THEN 1
--         WHEN 'table_level_1' THEN 1
--         WHEN 'ingredient_storage_1' THEN 1
--         ELSE 0
--     END,
--     'PUP_' || u."UpgradeKey", 'ACTIVE', CURRENT_TIMESTAMP, CURRENT_TIMESTAMP, CURRENT_TIMESTAMP
-- FROM public."Upgrades" u
-- WHERE u."UpgradeKey" IN ('mortar_level_1', 'stove_level_1', 'table_level_1', 'ingredient_storage_1')
--   AND u."Status" = 'PUBLISHED'
-- ON CONFLICT ("PlayerPK", "UpgradePK") DO UPDATE SET
--     "Level" = EXCLUDED."Level",
--     "UpdatedDate" = CURRENT_TIMESTAMP,
--     "PurchasedDate" = EXCLUDED."PurchasedDate";

-- Option 2: Auto-populate for ALL existing players (level 1 on first upgrade of each category)
INSERT INTO public."PlayerUpgrades" ("PlayerPK", "UpgradePK", "Level", "Code", "Status", "CreatedDate", "UpdatedDate", "PurchasedDate")
SELECT u."Id", up."PK", 1, 'PUP_' || up."UpgradeKey", 'ACTIVE', CURRENT_TIMESTAMP, CURRENT_TIMESTAMP, CURRENT_TIMESTAMP
FROM public."Users" u
CROSS JOIN LATERAL (
    SELECT "PK", "UpgradeKey" FROM public."Upgrades" 
    WHERE "Status" = 'PUBLISHED' 
      AND "UpgradeKey" IN ('mortar_level_1', 'stove_level_1', 'table_level_1', 'ingredient_storage_1')
) up
WHERE u."IsSuspended" = false
  AND NOT EXISTS (
      SELECT 1 FROM public."PlayerUpgrades" pu 
      WHERE pu."PlayerPK" = u."Id" AND pu."UpgradePK" = up."PK"
  );

-- Verify the data
SELECT usr."Email", pu."UpgradeKey", pu."Level", up."DisplayName", up."Category", up."Price"
FROM public."PlayerUpgrades" pu
JOIN public."Users" usr ON usr."Id" = pu."PlayerPK"
JOIN public."Upgrades" up ON up."PK" = pu."UpgradePK"
WHERE usr."IsSuspended" = false
ORDER BY usr."Email", up."Category", up."Price";