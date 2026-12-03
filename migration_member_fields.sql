-- Migration: Add member registration fields to Users table
-- Run this on production database

ALTER TABLE "Users" ADD COLUMN IF NOT EXISTS "PinHash" character varying(256);
ALTER TABLE "Users" ADD COLUMN IF NOT EXISTS "IsMember" boolean NOT NULL DEFAULT false;

-- Unique index on Email (only for non-null values)
CREATE UNIQUE INDEX IF NOT EXISTS "IX_Users_Email" ON "Users" ("Email") WHERE "Email" IS NOT NULL;

-- Verify
SELECT column_name, data_type FROM information_schema.columns 
WHERE table_name = 'Users' AND column_name IN ('PinHash', 'IsMember');