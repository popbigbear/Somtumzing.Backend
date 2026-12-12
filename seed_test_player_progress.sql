-- ============================================
-- Simple seed for ONE test player (easier to understand)
-- Replace the UUID below with an actual User.Id from Users table
-- ============================================
-- Instructions:
-- 1. Get a player UUID: SELECT "Id", "Email" FROM "Users" LIMIT 5;
-- 2. Replace 'YOUR_PLAYER_UUID' in the script below
-- 3. Run this script

DO $$
DECLARE
    v_player_pk UUID := 'YOUR_PLAYER_UUID'::UUID;  -- ⚠️ REPLACE THIS
    v_stage1_pk UUID;
    v_stage2_pk UUID;
    v_stage3_pk UUID;
BEGIN
    -- Get stage PKs
    SELECT "PK" INTO v_stage1_pk FROM "Stages" WHERE "StageKey" = 'market_novice';
    SELECT "PK" INTO v_stage2_pk FROM "Stages" WHERE "StageKey" = 'night_market';
    SELECT "PK" INTO v_stage3_pk FROM "Stages" WHERE "StageKey" = 'festival_plaza';

    -- Clean existing progress for this player (optional - remove if you want to keep)
    DELETE FROM "PlayerStageProgress" WHERE "UserPK" = v_player_pk;
    DELETE FROM "GameSessions" WHERE "UserPK" = v_player_pk;

    -- ==========================================
    -- Stage 1 (market_novice): COMPLETED, 3 stars best
    -- ==========================================
    INSERT INTO "PlayerStageProgress" ("PK", "Code", "Status", "UserPK", "StagePK", "BestStars", "TotalStars", "BestNetProfit", "FirstCompletedDate", "LastPlayedDate", "CreatedDate", "UpdatedDate")
    VALUES (
        gen_random_uuid(), 'PSP_STAGE1_001', 'COMPLETED', v_player_pk, v_stage1_pk,
        3,  -- BestStars
        12, -- TotalStars (played multiple times)
        4200, -- BestNetProfit
        NOW() - INTERVAL '7 days',
        NOW() - INTERVAL '1 day',
        NOW() - INTERVAL '10 days',
        NOW() - INTERVAL '1 day'
    );

    -- Stage 1 history: 8 sessions
    INSERT INTO "GameSessions" ("PK", "Code", "Status", "UserPK", "StagePK", "ConfigVersion", "RulesetKey", "SessionType", "StartedDate", "ExpectedEndDate", "EndedDate", "SettledDate", "SessionVersion", "GrossRevenue", "NetProfit", "EarnedStars", "DailyRating", "CreatedDate", "UpdatedDate")
    VALUES
        -- Run 1: Failed (0 stars) - 2500 gross, 1750 net
        (gen_random_uuid(), 'SES_S1_R01', 'COMPLETED', v_player_pk, v_stage1_pk, 1, 'DEFAULT', 'NORMAL', NOW() - INTERVAL '10 days', NOW() - INTERVAL '10 days' + INTERVAL '180 seconds', NOW() - INTERVAL '10 days' + INTERVAL '180 seconds', NOW() - INTERVAL '10 days' + INTERVAL '180 seconds', 1, 2500, 1750, 0, 0.65, NOW() - INTERVAL '10 days', NOW() - INTERVAL '10 days'),
        -- Run 2: 1 star - 3200 gross (64% of target 5000)
        (gen_random_uuid(), 'SES_S1_R02', 'COMPLETED', v_player_pk, v_stage1_pk, 1, 'DEFAULT', 'NORMAL', NOW() - INTERVAL '9 days', NOW() - INTERVAL '9 days' + INTERVAL '180 seconds', NOW() - INTERVAL '9 days' + INTERVAL '180 seconds', NOW() - INTERVAL '9 days' + INTERVAL '180 seconds', 1, 3200, 2240, 1, 0.72, NOW() - INTERVAL '9 days', NOW() - INTERVAL '9 days'),
        -- Run 3: 2 stars - 3800 gross (76% of target)
        (gen_random_uuid(), 'SES_S1_R03', 'COMPLETED', v_player_pk, v_stage1_pk, 1, 'DEFAULT', 'NORMAL', NOW() - INTERVAL '8 days', NOW() - INTERVAL '8 days' + INTERVAL '180 seconds', NOW() - INTERVAL '8 days' + INTERVAL '180 seconds', NOW() - INTERVAL '8 days' + INTERVAL '180 seconds', 1, 3800, 2660, 2, 0.81, NOW() - INTERVAL '8 days', NOW() - INTERVAL '8 days'),
        -- Run 4: 3 stars! - 5500 gross (110% of target) - First completed
        (gen_random_uuid(), 'SES_S1_R04', 'COMPLETED', v_player_pk, v_stage1_pk, 1, 'DEFAULT', 'NORMAL', NOW() - INTERVAL '7 days', NOW() - INTERVAL '7 days' + INTERVAL '180 seconds', NOW() - INTERVAL '7 days' + INTERVAL '180 seconds', NOW() - INTERVAL '7 days' + INTERVAL '180 seconds', 1, 5500, 3850, 3, 0.95, NOW() - INTERVAL '7 days', NOW() - INTERVAL '7 days'),
        -- Run 5: 2 stars - 4200 gross
        (gen_random_uuid(), 'SES_S1_R05', 'COMPLETED', v_player_pk, v_stage1_pk, 1, 'DEFAULT', 'NORMAL', NOW() - INTERVAL '5 days', NOW() - INTERVAL '5 days' + INTERVAL '180 seconds', NOW() - INTERVAL '5 days' + INTERVAL '180 seconds', NOW() - INTERVAL '5 days' + INTERVAL '180 seconds', 1, 4200, 2940, 2, 0.88, NOW() - INTERVAL '5 days', NOW() - INTERVAL '5 days'),
        -- Run 6: 3 stars - 6000 gross (BestNetProfit = 4200)
        (gen_random_uuid(), 'SES_S1_R06', 'COMPLETED', v_player_pk, v_stage1_pk, 1, 'DEFAULT', 'NORMAL', NOW() - INTERVAL '3 days', NOW() - INTERVAL '3 days' + INTERVAL '180 seconds', NOW() - INTERVAL '3 days' + INTERVAL '180 seconds', NOW() - INTERVAL '3 days' + INTERVAL '180 seconds', 1, 6000, 4200, 3, 0.92, NOW() - INTERVAL '3 days', NOW() - INTERVAL '3 days'),
        -- Run 7: 1 star - 2800 gross
        (gen_random_uuid(), 'SES_S1_R07', 'COMPLETED', v_player_pk, v_stage1_pk, 1, 'DEFAULT', 'NORMAL', NOW() - INTERVAL '2 days', NOW() - INTERVAL '2 days' + INTERVAL '180 seconds', NOW() - INTERVAL '2 days' + INTERVAL '180 seconds', NOW() - INTERVAL '2 days' + INTERVAL '180 seconds', 1, 2800, 1960, 1, 0.70, NOW() - INTERVAL '2 days', NOW() - INTERVAL '2 days'),
        -- Run 8: 0 stars - abandoned? No, completed with low score
        (gen_random_uuid(), 'SES_S1_R08', 'COMPLETED', v_player_pk, v_stage1_pk, 1, 'DEFAULT', 'NORMAL', NOW() - INTERVAL '1 day', NOW() - INTERVAL '1 day' + INTERVAL '180 seconds', NOW() - INTERVAL '1 day' + INTERVAL '180 seconds', NOW() - INTERVAL '1 day' + INTERVAL '180 seconds', 1, 1800, 1260, 0, 0.58, NOW() - INTERVAL '1 day', NOW() - INTERVAL '1 day');

    -- ==========================================
    -- Stage 2 (night_market): UNLOCKED, 0 stars (player has 3+ stars, needs 5)
    -- Actually player has 3 BestStars from stage1, needs 5 total to unlock stage2
    -- Let's make player have completed with 2 stars best, so total = 3+2=5 -> unlocked
    -- ==========================================
    INSERT INTO "PlayerStageProgress" ("PK", "Code", "Status", "UserPK", "StagePK", "BestStars", "TotalStars", "BestNetProfit", "FirstCompletedDate", "LastPlayedDate", "CreatedDate", "UpdatedDate")
    VALUES (
        gen_random_uuid(), 'PSP_STAGE2_001', 'COMPLETED', v_player_pk, v_stage2_pk,
        2,  -- BestStars
        5,  -- TotalStars
        9500, -- BestNetProfit (target 15000, got 12666 gross * 0.75 = 9500)
        NOW() - INTERVAL '2 days',
        NOW() - INTERVAL '6 hours',
        NOW() - INTERVAL '6 days',
        NOW() - INTERVAL '6 hours'
    );

    -- Stage 2 history: 3 sessions
    INSERT INTO "GameSessions" ("PK", "Code", "Status", "UserPK", "StagePK", "ConfigVersion", "RulesetKey", "SessionType", "StartedDate", "ExpectedEndDate", "EndedDate", "SettledDate", "SessionVersion", "GrossRevenue", "NetProfit", "EarnedStars", "DailyRating", "CreatedDate", "UpdatedDate")
    VALUES
        -- Run 1: 1 star - 9000 gross (60% of 15000 target)
        (gen_random_uuid(), 'SES_S2_R01', 'COMPLETED', v_player_pk, v_stage2_pk, 1, 'DEFAULT', 'NORMAL', NOW() - INTERVAL '6 days', NOW() - INTERVAL '6 days' + INTERVAL '240 seconds', NOW() - INTERVAL '6 days' + INTERVAL '240 seconds', NOW() - INTERVAL '6 days' + INTERVAL '240 seconds', 1, 9000, 6750, 1, 0.75, NOW() - INTERVAL '6 days', NOW() - INTERVAL '6 days'),
        -- Run 2: 2 stars - 12666 gross (84% of target) - BestNetProfit 9500
        (gen_random_uuid(), 'SES_S2_R02', 'COMPLETED', v_player_pk, v_stage2_pk, 1, 'DEFAULT', 'NORMAL', NOW() - INTERVAL '2 days', NOW() - INTERVAL '2 days' + INTERVAL '240 seconds', NOW() - INTERVAL '2 days' + INTERVAL '240 seconds', NOW() - INTERVAL '2 days' + INTERVAL '240 seconds', 1, 12666, 9500, 2, 0.85, NOW() - INTERVAL '2 days', NOW() - INTERVAL '2 days'),
        -- Run 3: 2 stars - 11500 gross
        (gen_random_uuid(), 'SES_S2_R03', 'COMPLETED', v_player_pk, v_stage2_pk, 1, 'DEFAULT', 'NORMAL', NOW() - INTERVAL '6 hours', NOW() - INTERVAL '6 hours' + INTERVAL '240 seconds', NOW() - INTERVAL '6 hours' + INTERVAL '240 seconds', NOW() - INTERVAL '6 hours' + INTERVAL '240 seconds', 1, 11500, 8625, 2, 0.82, NOW() - INTERVAL '6 hours', NOW() - INTERVAL '6 hours');

    -- ==========================================
    -- Stage 3 (festival_plaza): LOCKED (needs 15 stars, player has 3+2=5)
    -- ==========================================
    INSERT INTO "PlayerStageProgress" ("PK", "Code", "Status", "UserPK", "StagePK", "BestStars", "TotalStars", "BestNetProfit", "CreatedDate", "UpdatedDate")
    VALUES (
        gen_random_uuid(), 'PSP_STAGE3_001', 'LOCKED', v_player_pk, v_stage3_pk,
        0, 0, 0, NOW(), NOW()
    );

    RAISE NOTICE 'Seed completed for player %', v_player_pk;
    RAISE NOTICE 'Stage 1: BestStars=3, TotalStars=12, BestNetProfit=4200';
    RAISE NOTICE 'Stage 2: BestStars=2, TotalStars=5, BestNetProfit=9500';
    RAISE NOTICE 'Stage 3: LOCKED (needs 15 stars, player has 5)';
    RAISE NOTICE 'Total Player Stars (BestStars sum): 3 + 2 = 5';
END $$;

-- Verify
SELECT 
    u."Email",
    s."StageKey",
    psp."Status",
    psp."BestStars",
    psp."TotalStars",
    psp."BestNetProfit"
FROM "PlayerStageProgress" psp
JOIN "Users" u ON u."Id" = psp."UserPK"
JOIN "Stages" s ON s."PK" = psp."StagePK"
WHERE psp."UserPK" = 'YOUR_PLAYER_UUID'::UUID  -- ⚠️ REPLACE THIS
ORDER BY s."SortOrder";