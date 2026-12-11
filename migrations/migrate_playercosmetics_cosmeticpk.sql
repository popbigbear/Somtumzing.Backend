-- Add CosmeticPK to PlayerCosmetics and create FK to master Cosmetics table
-- Run this AFTER create_cosmetics_master_table.sql

-- 1. Add CosmeticPK column to PlayerCosmetics
ALTER TABLE public."PlayerCosmetics" 
ADD COLUMN IF NOT EXISTS "CosmeticPK" uuid NULL;

-- 2. Add index for the FK
CREATE INDEX IF NOT EXISTS "IX_PlayerCosmetics_CosmeticPK" ON public."PlayerCosmetics" ("CosmeticPK");

-- 3. Populate CosmeticPK from Cosmetics master table (matching by CosmeticKey)
UPDATE public."PlayerCosmetics" pc
SET "CosmeticPK" = c."PK"
FROM public."Cosmetics" c
WHERE pc."CosmeticKey" = c."CosmeticKey"
  AND pc."CosmeticPK" IS NULL;

-- 4. Add FK constraint (only if all PlayerCosmetics have valid CosmeticPK)
-- Note: This will fail if there are orphaned PlayerCosmetics records
-- Run step 3 first and verify all records are matched
ALTER TABLE public."PlayerCosmetics"
ADD CONSTRAINT "FK_PlayerCosmetics_Cosmetics_CosmeticPK"
    FOREIGN KEY ("CosmeticPK") REFERENCES public."Cosmetics"("PK") ON DELETE RESTRICT;

-- 5. Make CosmeticPK NOT NULL after successful FK creation (optional, requires all records matched)
-- ALTER TABLE public."PlayerCosmetics" ALTER COLUMN "CosmeticPK" SET NOT NULL;