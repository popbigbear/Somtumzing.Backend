-- Add LastEnergyRecoveryAt column to Users table for energy recovery tracking
-- Run this on production database

ALTER TABLE "Users" 
ADD COLUMN IF NOT EXISTS "LastEnergyRecoveryAt" TIMESTAMP WITH TIME ZONE;

COMMENT ON COLUMN "Users"."LastEnergyRecoveryAt" IS 'Last time energy was recovered via hourly regeneration';

-- Backfill: Set to current time for existing users (they start fresh recovery cycle)
UPDATE "Users" 
SET "LastEnergyRecoveryAt" = NOW()
WHERE "LastEnergyRecoveryAt" IS NULL;