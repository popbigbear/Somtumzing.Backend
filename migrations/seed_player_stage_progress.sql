-- Seed sample PlayerStageProgress and GameSessions data for testing
-- Run AFTER seed_stages.sql and AFTER creating test players
-- This creates realistic progression data for testing

-- ============================================
-- 1. Sample PlayerStageProgress for existing players
-- Gives players realistic progress (some stages completed, some unlocked)
-- ============================================

-- For each existing player, create progress records:
-- - Stage 1 (market_novice): COMPLETED with 2-3 stars (everyone)
-- - Stage 2 (night_market): UNLOCKED or COMPLETED (requires 5 stars total)
-- - Stage 3+ (festival_plaza, etc.): LOCKED (requires more stars)

-- First, let's see current stages
DO $$
DECLARE
    v_stage1_pk UUID;
    v_stage2_pk UUID;
    v_stage3_pk UUID;
    v_stage4_pk UUID;
    v_stage5_pk UUID;
    v_player RECORD;
    v_random NUMERIC;
BEGIN
    -- Get stage PKs
    SELECT "PK" INTO v_stage1_pk FROM "Stages" WHERE "StageKey" = 'market_novice' AND "Status" = 'PUBLISHED';
    SELECT "PK" INTO v_stage2_pk FROM "Stages" WHERE "StageKey" = 'night_market' AND "Status" = 'PUBLISHED';
    SELECT "PK" INTO v_stage3_pk FROM "Stages" WHERE "StageKey" = 'festival_plaza' AND "Status" = 'PUBLISHED';
    SELECT "PK" INTO v_stage4_pk FROM "Stages" WHERE "StageKey" = 'tourist_zone' AND "Status" = 'PUBLISHED';
    SELECT "PK" INTO v_stage5_pk FROM "Stages" WHERE "StageKey" = 'vip_district' AND "Status" = 'PUBLISHED';

    -- For each player, create progress with varying levels based on random
    FOR v_player IN SELECT "Id" FROM "Users" WHERE "IsSuspended" = false LOOP
        v_random := random();

        -- Stage 1: Everyone completes with 2-3 stars (gives 2-3 total stars)
        INSERT INTO "PlayerStageProgress" ("PK", "Code", "Status", "UserPK", "StagePK", "BestStars", "TotalStars", "BestNetProfit", "FirstCompletedDate", "LastPlayedDate", "CreatedDate", "UpdatedDate")
        VALUES (
            gen_random_uuid(),
            'PSP_' || substr(md5(random()::text), 1, 12),
            'COMPLETED',
            v_player."Id",
            v_stage1_pk,
            CASE WHEN v_random < 0.5 THEN 3 ELSE 2 END,  -- 50% get 3 stars, 50% get 2 stars
            5,  -- TotalStars (accumulated from multiple plays)
            3500 + (random() * 2000),  -- BestNetProfit: 3500-5500
            NOW() - INTERVAL '7 days',
            NOW() - INTERVAL '1 day',
            NOW() - INTERVAL '7 days',
            NOW() - INTERVAL '1 day'
        )
        ON CONFLICT ("UserPK", "StagePK") DO UPDATE SET
            "Status" = EXCLUDED."Status",
            "BestStars" = GREATEST("PlayerStageProgress"."BestStars", EXCLUDED."BestStars"),
            "TotalStars" = "PlayerStageProgress"."TotalStars" + EXCLUDED."TotalStars",
            "BestNetProfit" = GREATEST("PlayerStageProgress"."BestNetProfit", EXCLUDED."BestNetProfit"),
            "LastPlayedDate" = EXCLUDED."LastPlayedDate",
            "UpdatedDate" = NOW();

        -- Stage 2: 30% of players completed, 40% unlocked but not completed, 30% still locked
        -- Requires 5 total stars. Players with 3 stars from stage1 + something...
        -- For testing, we'll vary by random
        IF v_random < 0.7 THEN  -- 70% have access to stage 2 (unlocked or completed)
            INSERT INTO "PlayerStageProgress" ("PK", "Code", "Status", "UserPK", "StagePK", "BestStars", "TotalStars", "BestNetProfit", "FirstCompletedDate", "LastPlayedDate", "CreatedDate", "UpdatedDate")
            VALUES (
                gen_random_uuid(),
                'PSP_' || substr(md5(random()::text), 1, 12),
                CASE WHEN v_random < 0.3 THEN 'COMPLETED' ELSE 'UNLOCKED' END,
                v_player."Id",
                v_stage2_pk,
                CASE WHEN v_random < 0.3 THEN (CASE WHEN random() < 0.5 THEN 2 ELSE 1 END) ELSE 0 END,
                CASE WHEN v_random < 0.3 THEN 3 ELSE 0 END,
                CASE WHEN v_random < 0.3 THEN 8000 + (random() * 5000) ELSE 0 END,
                CASE WHEN v_random < 0.3 THEN NOW() - INTERVAL '3 days' ELSE NULL END,
                NOW() - INTERVAL '2 days',
                NOW() - INTERVAL '5 days',
                NOW() - INTERVAL '2 days'
            )
            ON CONFLICT ("UserPK", "StagePK") DO UPDATE SET
                "Status" = EXCLUDED."Status",
                "BestStars" = GREATEST("PlayerStageProgress"."BestStars", EXCLUDED."BestStars"),
                "TotalStars" = "PlayerStageProgress"."TotalStars" + EXCLUDED."TotalStars",
                "BestNetProfit" = GREATEST("PlayerStageProgress"."BestNetProfit", EXCLUDED."BestNetProfit"),
                "LastPlayedDate" = EXCLUDED."LastPlayedDate",
                "UpdatedDate" = NOW();
        END IF;

        -- Stage 3: Only 10% unlocked (requires 15 stars - very few players)
        IF v_random < 0.1 THEN
            INSERT INTO "PlayerStageProgress" ("PK", "Code", "Status", "UserPK", "StagePK", "BestStars", "TotalStars", "BestNetProfit", "FirstCompletedDate", "LastPlayedDate", "CreatedDate", "UpdatedDate")
            VALUES (
                gen_random_uuid(),
                'PSP_' || substr(md5(random()::text), 1, 12),
                'UNLOCKED',
                v_player."Id",
                v_stage3_pk,
                0, 0, 0, NULL,
                NOW() - INTERVAL '1 day',
                NOW() - INTERVAL '2 days',
                NOW() - INTERVAL '1 day'
            )
            ON CONFLICT ("UserPK", "StagePK") DO NOTHING;
        END IF;

        -- Stage 4 & 5: Locked for everyone (requires 30 and 50 stars)
        INSERT INTO "PlayerStageProgress" ("PK", "Code", "Status", "UserPK", "StagePK", "BestStars", "TotalStars", "BestNetProfit", "CreatedDate", "UpdatedDate")
        VALUES 
            (gen_random_uuid(), 'PSP_' || substr(md5(random()::text), 1, 12), 'LOCKED', v_player."Id", v_stage4_pk, 0, 0, 0, NOW(), NOW()),
            (gen_random_uuid(), 'PSP_' || substr(md5(random()::text), 1, 12), 'LOCKED', v_player."Id", v_stage5_pk, 0, 0, 0, NOW(), NOW())
        ON CONFLICT ("UserPK", "StagePK") DO NOTHING;

    END LOOP;

    RAISE NOTICE 'PlayerStageProgress seed completed.';
END $$;

-- ============================================
-- 2. Sample GameSessions history for testing
-- Creates past run history for each player
-- ============================================

DO $$
DECLARE
    v_player RECORD;
    v_stage1_pk UUID;
    v_stage2_pk UUID;
    v_session_date TIMESTAMP;
    v_gross DECIMAL;
    v_net DECIMAL;
    v_stars INT;
    v_i INT;
BEGIN
    SELECT "PK" INTO v_stage1_pk FROM "Stages" WHERE "StageKey" = 'market_novice';
    SELECT "PK" INTO v_stage2_pk FROM "Stages" WHERE "StageKey" = 'night_market';

    FOR v_player IN SELECT "Id" FROM "Users" WHERE "IsSuspended" = false LOOP
        -- Create 5-15 past sessions for stage 1
        FOR v_i IN 1..(5 + floor(random() * 10)::INT) LOOP
            v_session_date := NOW() - INTERVAL '1 day' * (random() * 14)::INT - INTERVAL '1 hour' * (random() * 23)::INT;
            v_gross := 2000 + (random() * 6000);  -- 2000-8000 gross (target is 5000)
            v_net := v_gross * 0.7;  -- 30% cost rate for stage 1
            v_stars := CASE 
                WHEN v_gross >= 5000 THEN 3
                WHEN v_gross >= 3500 THEN 2
                WHEN v_gross >= 2000 THEN 1
                ELSE 0
            END;

            INSERT INTO "GameSessions" ("PK", "Code", "Status", "UserPK", "StagePK", "ConfigVersion", "RulesetKey", "SessionType", "StartedDate", "ExpectedEndDate", "EndedDate", "SettledDate", "SessionVersion", "GrossRevenue", "NetProfit", "EarnedStars", "DailyRating", "CreatedDate", "UpdatedDate")
            VALUES (
                gen_random_uuid(),
                'SES_' || substr(md5(random()::text), 1, 12),
                'COMPLETED',
                v_player."Id",
                v_stage1_pk,
                1,
                'DEFAULT',
                'NORMAL',
                v_session_date,
                v_session_date + INTERVAL '180 seconds',
                v_session_date + INTERVAL '180 seconds',
                v_session_date + INTERVAL '180 seconds',
                1,
                v_gross,
                v_net,
                v_stars,
                0.7 + (random() * 0.3),  -- DailyRating 0.7-1.0
                v_session_date,
                v_session_date
            );
        END LOOP;

        -- Create 0-5 past sessions for stage 2 (if player has access)
        IF EXISTS (SELECT 1 FROM "PlayerStageProgress" WHERE "UserPK" = v_player."Id" AND "StagePK" = v_stage2_pk AND "Status" != 'LOCKED') THEN
            FOR v_i IN 1..floor(random() * 5)::INT LOOP
                v_session_date := NOW() - INTERVAL '1 day' * (random() * 7)::INT;
                v_gross := 8000 + (random() * 12000);  -- 8000-20000 gross (target is 15000)
                v_net := v_gross * 0.75;  -- 25% cost rate for stage 2
                v_stars := CASE 
                    WHEN v_gross >= 15000 THEN 3
                    WHEN v_gross >= 10500 THEN 2
                    WHEN v_gross >= 6000 THEN 1
                    ELSE 0
                END;

                INSERT INTO "GameSessions" ("PK", "Code", "Status", "UserPK", "StagePK", "ConfigVersion", "RulesetKey", "SessionType", "StartedDate", "ExpectedEndDate", "EndedDate", "SettledDate", "SessionVersion", "GrossRevenue", "NetProfit", "EarnedStars", "DailyRating", "CreatedDate", "UpdatedDate")
                VALUES (
                    gen_random_uuid(),
                    'SES_' || substr(md5(random()::text), 1, 12),
                    'COMPLETED',
                    v_player."Id",
                    v_stage2_pk,
                    1,
                    'DEFAULT',
                    'NORMAL',
                    v_session_date,
                    v_session_date + INTERVAL '240 seconds',
                    v_session_date + INTERVAL '240 seconds',
                    v_session_date + INTERVAL '240 seconds',
                    1,
                    v_gross,
                    v_net,
                    v_stars,
                    0.6 + (random() * 0.4),
                    v_session_date,
                    v_session_date
                );
            END LOOP;
        END IF;
    END LOOP;

    RAISE NOTICE 'GameSessions seed completed.';
END $$;

-- ============================================
-- 3. Verify results
-- ============================================

SELECT 
    u."Email",
    s."StageKey",
    s."DisplayName",
    psp."Status",
    psp."BestStars",
    psp."TotalStars",
    psp."BestNetProfit",
    psp."FirstCompletedDate",
    psp."LastPlayedDate"
FROM "Users" u
JOIN "PlayerStageProgress" psp ON psp."UserPK" = u."Id"
JOIN "Stages" s ON s."PK" = psp."StagePK"
WHERE u."IsSuspended" = false
ORDER BY u."Email", s."SortOrder"
LIMIT 30;

SELECT 
    COUNT(*) as total_sessions,
    AVG("GrossRevenue") as avg_gross,
    AVG("NetProfit") as avg_net,
    AVG("EarnedStars") as avg_stars,
    MAX("EarnedStars") as max_stars
FROM "GameSessions"
WHERE "Status" = 'COMPLETED';