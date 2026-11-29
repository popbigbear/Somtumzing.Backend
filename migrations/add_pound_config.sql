-- Migration: Add pound (minigame) timing config to GameConfigs table
-- Generated: 2026-11-29

-- Add new columns to GameConfigs table
ALTER TABLE "GameConfigs"
ADD COLUMN IF NOT EXISTS "PoundSecondsBase" INT4 DEFAULT 10,
ADD COLUMN IF NOT EXISTS "PoundSecondsPerLevel" INT4 DEFAULT -1,
ADD COLUMN IF NOT EXISTS "PoundSpeedCardReduction" INT4 DEFAULT 2,
ADD COLUMN IF NOT EXISTS "PoundMortarReduction" INT4 DEFAULT 1;

-- Update existing records with default values
UPDATE "GameConfigs"
SET
    "PoundSecondsBase" = 10,
    "PoundSecondsPerLevel" = -1,
    "PoundSpeedCardReduction" = 2,
    "PoundMortarReduction" = 1
WHERE "PoundSecondsBase" IS NULL
   OR "PoundSecondsPerLevel" IS NULL
   OR "PoundSpeedCardReduction" IS NULL
   OR "PoundMortarReduction" IS NULL;

-- Rollback (if needed)
-- ALTER TABLE "GameConfigs"
-- DROP COLUMN IF EXISTS "PoundSecondsBase",
-- DROP COLUMN IF EXISTS "PoundSecondsPerLevel",
-- DROP COLUMN IF EXISTS "PoundSpeedCardReduction",
-- DROP COLUMN IF EXISTS "PoundMortarReduction";
