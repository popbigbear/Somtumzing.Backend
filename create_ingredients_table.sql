-- Create Ingredients master table
-- Run this on production database

CREATE TABLE IF NOT EXISTS "Ingredients" (
    "PK" UUID NOT NULL DEFAULT gen_random_uuid(),
    "Code" VARCHAR(40) NOT NULL,
    "Status" VARCHAR(20) NOT NULL DEFAULT 'ACTIVE',
    "ItemKey" VARCHAR(64) NOT NULL,
    "DisplayName" VARCHAR(160) NOT NULL,
    "Description" TEXT,
    "ImageUrl" VARCHAR(500),
    "PricePerUnit" INTEGER NOT NULL DEFAULT 0,
    "BaseMaxQuantity" INTEGER NOT NULL DEFAULT 30,
    "MaxQuantityPerLevel" INTEGER NOT NULL DEFAULT 10,
    "SortOrder" INTEGER NOT NULL DEFAULT 0,
    "Category" VARCHAR(32) NOT NULL DEFAULT 'basic',
    "CreatedDate" TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    "UpdatedDate" TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    "CreatedBy" UUID,
    "UpdatedBy" UUID,
    CONSTRAINT "PK_Ingredients" PRIMARY KEY ("PK"),
    CONSTRAINT "UK_Ingredients_ItemKey" UNIQUE ("ItemKey"),
    CONSTRAINT "UK_Ingredients_Code" UNIQUE ("Code")
);

CREATE INDEX IF NOT EXISTS "IX_Ingredients_Status" ON "Ingredients" ("Status");
CREATE INDEX IF NOT EXISTS "IX_Ingredients_SortOrder" ON "Ingredients" ("SortOrder");

COMMENT ON TABLE "Ingredients" IS 'Master data for ingredients (วัตถุดิบหลัก)';
COMMENT ON COLUMN "Ingredients"."ItemKey" IS 'Unique key like chili, lime, fish, sugar, fermented';
COMMENT ON COLUMN "Ingredients"."BaseMaxQuantity" IS 'Base max quantity at level 1';
COMMENT ON COLUMN "Ingredients"."MaxQuantityPerLevel" IS 'Additional max quantity per level';
COMMENT ON COLUMN "Ingredients"."PricePerUnit" IS 'Price in coins per unit';

-- Add IngredientPK to PlayerIngredients (if not exists)
DO $$ 
BEGIN
    IF NOT EXISTS (SELECT 1 FROM information_schema.columns 
                   WHERE table_name = 'PlayerIngredients' AND column_name = 'IngredientPK') THEN
        ALTER TABLE "PlayerIngredients" ADD COLUMN "IngredientPK" UUID;
    END IF;
END $$;

-- Add FK constraint (after data migration)
-- ALTER TABLE "PlayerIngredients" 
--     ADD CONSTRAINT "FK_PlayerIngredients_IngredientPK" 
--     FOREIGN KEY ("IngredientPK") REFERENCES "Ingredients" ("PK") ON DELETE RESTRICT;

-- Create unique index on PlayerPK + IngredientPK
CREATE UNIQUE INDEX IF NOT EXISTS "IX_PlayerIngredients_PlayerPK_IngredientPK" 
ON "PlayerIngredients" ("PlayerPK", "IngredientPK");

COMMENT ON COLUMN "PlayerIngredients"."IngredientPK" IS 'FK to Ingredients master table';