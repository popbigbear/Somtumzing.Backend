-- Backfill ItemKey for PlayerIngredients where it's NULL/empty or out of sync
-- Run this on production after deploying the code fix
-- Safe to run multiple times (idempotent)

-- 1. Fill NULL/empty ItemKey from Ingredients master table via IngredientPK
UPDATE "PlayerIngredients" pi
SET "ItemKey" = i."ItemKey"
FROM "Ingredients" i
WHERE pi."IngredientPK" = i."PK"
  AND (pi."ItemKey" IS NULL OR pi."ItemKey" = '');

-- 2. Sync ItemKey where it exists but doesn't match master (data drift fix)
UPDATE "PlayerIngredients" pi
SET "ItemKey" = i."ItemKey",
    "UpdatedDate" = NOW()
FROM "Ingredients" i
WHERE pi."IngredientPK" = i."PK"
  AND pi."ItemKey" <> i."ItemKey";

-- 3. For any remaining rows with NULL IngredientPK but valid ItemKey, fix IngredientPK
UPDATE "PlayerIngredients" pi
SET "IngredientPK" = i."PK",
    "UpdatedDate" = NOW()
FROM "Ingredients" i
WHERE pi."ItemKey" = i."ItemKey"
  AND pi."IngredientPK" IS NULL;

-- Verify: should return 0 rows
SELECT COUNT(*) AS orphaned_count
FROM "PlayerIngredients" pi
WHERE pi."ItemKey" IS NULL OR pi."ItemKey" = ''
   OR pi."IngredientPK" IS NULL;

-- Verify sync status
SELECT 
    COUNT(*) AS total_records,
    COUNT(*) FILTER (WHERE pi."ItemKey" = i."ItemKey") AS synced,
    COUNT(*) FILTER (WHERE pi."ItemKey" <> i."ItemKey") AS out_of_sync
FROM "PlayerIngredients" pi
JOIN "Ingredients" i ON i."PK" = pi."IngredientPK";