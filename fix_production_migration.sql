-- Migration: AddDailyRewardClaimsAndClaimedDays
-- Run this on production database to fix the missing table error

-- 1. Add ClaimedDays column to PlayerDailyRewards if not exists
DO $$
BEGIN
    IF NOT EXISTS (
        SELECT 1 FROM information_schema.columns 
        WHERE table_name = 'PlayerDailyRewards' AND column_name = 'ClaimedDays'
    ) THEN
        ALTER TABLE "PlayerDailyRewards" 
        ADD COLUMN "ClaimedDays" text NOT NULL DEFAULT '[]';
        RAISE NOTICE 'Added ClaimedDays column';
    ELSE
        RAISE NOTICE 'ClaimedDays column already exists';
    END IF;
END $$;

-- 2. Create DailyRewardClaims table if not exists
CREATE TABLE IF NOT EXISTS "DailyRewardClaims" (
    "PK" uuid NOT NULL DEFAULT (gen_random_uuid()),
    "Code" character varying(40) NOT NULL,
    "CreatedDate" timestamp with time zone NOT NULL DEFAULT (CURRENT_TIMESTAMP),
    "CreatedBy" uuid,
    "UpdatedDate" timestamp with time zone NOT NULL DEFAULT (CURRENT_TIMESTAMP),
    "UpdatedBy" uuid,
    "Status" character varying(24) NOT NULL DEFAULT 'ACTIVE',
    "PlayerPK" uuid NOT NULL,
    "Day" integer NOT NULL,
    "Coins" integer NOT NULL,
    "Streak" integer NOT NULL,
    CONSTRAINT "PK_DailyRewardClaims" PRIMARY KEY ("PK"),
    CONSTRAINT "CK_DailyRewardClaims_Status" CHECK ("Status" IN ('ACTIVE')),
    CONSTRAINT "FK_DailyRewardClaims_Users_CreatedBy" FOREIGN KEY ("CreatedBy") REFERENCES "Users" ("Id") ON DELETE RESTRICT,
    CONSTRAINT "FK_DailyRewardClaims_Users_PlayerPK" FOREIGN KEY ("PlayerPK") REFERENCES "Users" ("Id") ON DELETE RESTRICT,
    CONSTRAINT "FK_DailyRewardClaims_Users_UpdatedBy" FOREIGN KEY ("UpdatedBy") REFERENCES "Users" ("Id") ON DELETE RESTRICT
);

-- 3. Create indexes if not exists
CREATE UNIQUE INDEX IF NOT EXISTS "IX_DailyRewardClaims_PlayerPK_Day" 
ON "DailyRewardClaims" ("PlayerPK", "Day");

CREATE UNIQUE INDEX IF NOT EXISTS "IX_DailyRewardClaims_Code" 
ON "DailyRewardClaims" ("Code");

CREATE INDEX IF NOT EXISTS "IX_DailyRewardClaims_CreatedBy" 
ON "DailyRewardClaims" ("CreatedBy");

CREATE INDEX IF NOT EXISTS "IX_DailyRewardClaims_UpdatedBy" 
ON "DailyRewardClaims" ("UpdatedBy");

-- 4. Mark migrations as applied (so EF doesn't try to re-run them)
INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion") 
VALUES 
    ('20261119005444_FixPlayerUpgradeRelations', '10.0.4'),
    ('20261201084903_AddDailyRewardClaimsAndClaimedDays', '10.0.4')
ON CONFLICT DO NOTHING;

-- Verify
SELECT 'ClaimedDays column: ' || COUNT(*) FROM information_schema.columns WHERE table_name = 'PlayerDailyRewards' AND column_name = 'ClaimedDays'
UNION ALL
SELECT 'DailyRewardClaims table: ' || COUNT(*) FROM information_schema.tables WHERE table_name = 'DailyRewardClaims';