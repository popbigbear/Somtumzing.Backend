-- Fix FK constraint for PlayerIngredients.IngredientPK
-- Run this on production database to fix the "IngredientPK1 does not exist" error

-- First, check if the bad shadow column exists and drop it
DO $$
BEGIN
    IF EXISTS (
        SELECT 1 FROM information_schema.columns 
        WHERE table_name = 'PlayerIngredients' AND column_name = 'IngredientPK1'
    ) THEN
        ALTER TABLE "PlayerIngredients" DROP COLUMN "IngredientPK1";
    END IF;
END $$;

-- Ensure IngredientPK column exists
DO $$
BEGIN
    IF NOT EXISTS (
        SELECT 1 FROM information_schema.columns 
        WHERE table_name = 'PlayerIngredients' AND column_name = 'IngredientPK'
    ) THEN
        ALTER TABLE "PlayerIngredients" ADD COLUMN "IngredientPK" UUID;
    END IF;
END $$;

-- Update PlayerIngredients.IngredientPK from Ingredients table (if not already done)
UPDATE "PlayerIngredients" pi
SET "IngredientPK" = i."PK"
FROM "Ingredients" i
WHERE pi."ItemKey" = i."ItemKey"
  AND pi."IngredientPK" IS NULL;

-- Add FK constraint
DO $$
BEGIN
    IF NOT EXISTS (
        SELECT 1 FROM information_schema.table_constraints 
        WHERE constraint_name = 'FK_PlayerIngredients_IngredientPK' 
        AND table_name = 'PlayerIngredients'
    ) THEN
        ALTER TABLE "PlayerIngredients" 
            ADD CONSTRAINT "FK_PlayerIngredients_IngredientPK" 
            FOREIGN KEY ("IngredientPK") REFERENCES "Ingredients" ("PK") ON DELETE RESTRICT;
    END IF;
END $$;

-- Recreate unique index
DROP INDEX IF EXISTS "IX_PlayerIngredients_PlayerPK_IngredientPK";
CREATE UNIQUE INDEX "IX_PlayerIngredients_PlayerPK_IngredientPK" 
ON "PlayerIngredients" ("PlayerPK", "IngredientPK");

-- Verify
SELECT 
    tc.constraint_name,
    tc.table_name,
    kcu.column_name,
    ccu.table_name AS foreign_table_name,
    ccu.column_name AS foreign_column_name
FROM information_schema.table_constraints tc
JOIN information_schema.key_column_usage kcu ON tc.constraint_name = kcu.constraint_name
JOIN information_schema.constraint_column_usage ccu ON tc.constraint_name = ccu.constraint_name
WHERE tc.table_name = 'PlayerIngredients' AND tc.constraint_type = 'FOREIGN KEY';