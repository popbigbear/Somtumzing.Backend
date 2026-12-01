-- ALTER script to add claimed_days tracking to PlayerDailyRewards table
-- This allows tracking which specific days have been claimed in the 7-day cycle

-- Add JSONB column to track claimed days (array of day numbers that have been claimed)
ALTER TABLE "PlayerDailyRewards" 
ADD COLUMN "ClaimedDays" jsonb DEFAULT '[]'::jsonb;

-- Add index for efficient querying
CREATE INDEX "IX_PlayerDailyRewards_ClaimedDays" ON "PlayerDailyRewards" USING GIN ("ClaimedDays");

-- Example: Update existing records to have claimed days based on current streak
-- This assumes if CurrentStreak = N, then days 1 through N were claimed
UPDATE "PlayerDailyRewards"
SET "ClaimedDays" = (
    SELECT jsonb_agg(day_num ORDER BY day_num)
    FROM generate_series(1, "CurrentStreak") AS day_num
)
WHERE "CurrentStreak" > 0;

-- Example data for testing (insert test player with streak of 3)
-- INSERT INTO "PlayerDailyRewards" ("PK", "Code", "Status", "PlayerPK", "CurrentStreak", "LastClaimedDate", "TodayClaimed", "ClaimedDays", "CreatedDate", "UpdatedDate")
-- VALUES (
--     gen_random_uuid(),
--     'DLY_TEST001',
--     'ACTIVE',
--     '00000000-0000-0000-0000-000000000001'::uuid,  -- Replace with actual player PK
--     3,
--     NOW() - INTERVAL '1 day',
--     false,
--     '[1, 2, 3]'::jsonb,
--     NOW(),
--     NOW()
-- );