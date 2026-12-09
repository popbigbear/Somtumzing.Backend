-- Data migration: Populate IngredientPK in PlayerIngredients from ItemKey
-- Run this AFTER create_ingredients_table.sql and seed_ingredients.sql

-- Update PlayerIngredients.IngredientPK from Ingredients table
UPDATE "PlayerIngredients" pi
SET "IngredientPK" = i."PK"
FROM "Ingredients" i
WHERE pi."ItemKey" = i."ItemKey"
  AND pi."IngredientPK" IS NULL;

-- Verify no nulls
SELECT COUNT(*) as null_count FROM "PlayerIngredients" WHERE "IngredientPK" IS NULL;

-- Add FK constraint after migration
ALTER TABLE "PlayerIngredients" 
    ADD CONSTRAINT "FK_PlayerIngredients_IngredientPK" 
    FOREIGN KEY ("IngredientPK") REFERENCES "Ingredients" ("PK") ON DELETE RESTRICT;

-- Optional: Drop old ItemKey column after verification
-- ALTER TABLE "PlayerIngredients" DROP COLUMN "ItemKey";