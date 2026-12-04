-- Seed data for Achievements (ความสำเร็จ) และ Missions (ภารกิจ) - เป้าหมาย/Targets
-- Run this on production database
-- Tables: "Achievements", "Missions", "PlayerMissions", "PlayerStageProgress"

-- ============================================
-- 1. Achievements (ความสำเร็จหลัก) -> Table "Achievements"
-- ============================================

INSERT INTO "Achievements" ("PK", "Code", "Status", "AchievementKey", "Title", "Description", "TargetValue", "RewardCoins", "RewardDiamonds", "ImageUrl", "CreatedDate", "UpdatedDate")
VALUES
-- Milestone Achievements (Progress-based)
(gen_random_uuid(), 'ACH_001', 'ACTIVE', 'first_sale', 'ขายจานแรก', 'ขายส้มตำจานแรกของร้าน', 1, 50, 5, '/assets/images/achievements/first_sale.png', NOW(), NOW()),
(gen_random_uuid(), 'ACH_002', 'ACTIVE', 'serve_100', 'เซียนเสิร์ฟ 100', 'เสิร์ฟลูกค้ารวม 100 ราย', 100, 200, 10, '/assets/images/achievements/serve_100.png', NOW(), NOW()),
(gen_random_uuid(), 'ACH_003', 'ACTIVE', 'serve_1000', 'มาสเตอร์เซิร์ฟ 1000', 'เสิร์ฟลูกค้ารวม 1,000 ราย', 1000, 1000, 50, '/assets/images/achievements/serve_1000.png', NOW(), NOW()),
(gen_random_uuid(), 'ACH_004', 'ACTIVE', 'serve_10000', 'เลจэнด์เซิร์ฟ 10000', 'เสิร์ฟลูกค้ารวม 10,000 ราย', 10000, 5000, 200, '/assets/images/achievements/serve_10000.png', NOW(), NOW()),

-- Revenue Achievements
(gen_random_uuid(), 'ACH_005', 'ACTIVE', 'revenue_10k', 'รายได้ 10K', 'สะสมรายได้ 10,000 เหรียญ', 10000, 300, 15, '/assets/images/achievements/revenue_10k.png', NOW(), NOW()),
(gen_random_uuid(), 'ACH_006', 'ACTIVE', 'revenue_100k', 'รายได้ 100K', 'สะสมรายได้ 100,000 เหรียญ', 100000, 1500, 75, '/assets/images/achievements/revenue_100k.png', NOW(), NOW()),
(gen_random_uuid(), 'ACH_007', 'ACTIVE', 'revenue_1m', 'รายได้ 1M', 'สะสมรายได้ 1,000,000 เหรียญ', 1000000, 10000, 500, '/assets/images/achievements/revenue_1m.png', NOW(), NOW()),

-- Score Achievements
(gen_random_uuid(), 'ACH_008', 'ACTIVE', 'score_1000', 'คะแนน 1000', 'ทำคะแนนสูงสุด 1,000 ในหนึ่งรัน', 1000, 200, 10, '/assets/images/achievements/score_1000.png', NOW(), NOW()),
(gen_random_uuid(), 'ACH_009', 'ACTIVE', 'score_5000', 'คะแนน 5000', 'ทำคะแนนสูงสุด 5,000 ในหนึ่งรัน', 5000, 1000, 50, '/assets/images/achievements/score_5000.png', NOW(), NOW()),
(gen_random_uuid(), 'ACH_010', 'ACTIVE', 'score_10000', 'คะแนน 10000', 'ทำคะแนนสูงสุด 10,000 ในหนึ่งรัน', 10000, 3000, 150, '/assets/images/achievements/score_10000.png', NOW(), NOW()),

-- Upgrade Achievements
(gen_random_uuid(), 'ACH_011', 'ACTIVE', 'upgrade_all_5', 'อัปเกรดครบ 5', 'อัปเกรดทุกประเภทให้ถึงระดับ 5', 5, 500, 25, '/assets/images/achievements/upgrade_all_5.png', NOW(), NOW()),
(gen_random_uuid(), 'ACH_012', 'ACTIVE', 'upgrade_all_max', 'อัปเกรดเต็ม', 'อัปเกรดทุกประเภทให้ถึง Max Level', 10, 2000, 100, '/assets/images/achievements/upgrade_all_max.png', NOW(), NOW()),

-- Special Achievements
(gen_random_uuid(), 'ACH_013', 'ACTIVE', 'perfect_day', 'วันสมบูรณ์', 'เสิร์ฟครบ 50 ลูกค้าโดยไม่มีคำร้องเรียน', 50, 300, 20, '/assets/images/achievements/perfect_day.png', NOW(), NOW()),
(gen_random_uuid(), 'ACH_014', 'ACTIVE', 'chaos_master', 'จัดการความป่วน', 'แก้ไขความป่วน (Sabotage) สำเร็จ 20 ครั้ง', 20, 500, 30, '/assets/images/achievements/chaos_master.png', NOW(), NOW()),
(gen_random_uuid(), 'ACH_015', 'ACTIVE', 'vip_pleaser', 'ทำใจ VIP', 'เสิร์ฟลูกค้า VIP ให้พอใจ 10 ครั้ง', 10, 400, 25, '/assets/images/achievements/vip_pleaser.png', NOW(), NOW()),

-- Daily/Weekly Achievements
(gen_random_uuid(), 'ACH_016', 'ACTIVE', 'login_7', 'เข้าร่วม 7 วัน', 'ล็อกอินติดต่อกัน 7 วัน', 7, 200, 10, '/assets/images/achievements/login_7.png', NOW(), NOW()),
(gen_random_uuid(), 'ACH_017', 'ACTIVE', 'login_30', 'เข้าร่วม 30 วัน', 'ล็อกอินติดต่อกัน 30 วัน', 30, 1000, 50, '/assets/images/achievements/login_30.png', NOW(), NOW()),
(gen_random_uuid(), 'ACH_018', 'ACTIVE', 'daily_mission_10', 'ภารกิจประจำวัน 10', 'ทำภารกิจประจำวันสำเร็จ 10 ครั้ง', 10, 300, 15, '/assets/images/achievements/daily_mission_10.png', NOW(), NOW()),

-- Social/Referral
(gen_random_uuid(), 'ACH_019', 'ACTIVE', 'invite_5', 'เชิญเพื่อน 5', 'เชิญเพื่อนสมัครสมาชิก 5 คน', 5, 500, 30, '/assets/images/achievements/invite_5.png', NOW(), NOW()),
(gen_random_uuid(), 'ACH_020', 'ACTIVE', 'share_10', 'แชร์ 10 ครั้ง', 'แชร์ผลสำเร็จบนโซเชียล 10 ครั้ง', 10, 300, 10, '/assets/images/achievements/share_10.png', NOW(), NOW())

ON CONFLICT ("AchievementKey") DO NOTHING;

-- ============================================
-- 2. Missions (ภารกิจ Master) -> Table "Missions"
-- Note: Mission model only has basic fields (no Type, TargetValue, etc.)
-- Player progress is tracked in "PlayerMissions" with Progress/TargetValue
-- ============================================

INSERT INTO "Missions" ("PK", "Code", "Status", "MissionKey", "Title", "Description", "RewardCoins", "ImageUrl", "CreatedDate", "UpdatedDate")
VALUES
-- Daily Missions
(gen_random_uuid(), 'MIS_DAILY_01', 'ACTIVE', 'daily_serve_20', 'เสิร์ฟ 20 จาน', 'เสิร์ฟลูกค้า 20 จานในวันนี้', 100, '/assets/images/missions/daily_serve.png', NOW(), NOW()),
(gen_random_uuid(), 'MIS_DAILY_02', 'ACTIVE', 'daily_revenue_5000', 'รายได้ 5,000', 'ทำรายได้ 5,000 เหรียญในวันนี้', 150, '/assets/images/missions/daily_revenue.png', NOW(), NOW()),
(gen_random_uuid(), 'MIS_DAILY_03', 'ACTIVE', 'daily_perfect_5', 'เสิร์ฟสมบูรณ์ 5', 'เสิร์ฟให้พอใจ 5 คำสั่งซื้อติดต่อกัน', 120, '/assets/images/missions/daily_perfect.png', NOW(), NOW()),
(gen_random_uuid(), 'MIS_DAILY_04', 'ACTIVE', 'daily_chaos_3', 'จัดการความป่วน 3', 'แก้ไขความป่วน (Sabotage) 3 ครั้ง', 150, '/assets/images/missions/daily_chaos.png', NOW(), NOW()),
(gen_random_uuid(), 'MIS_DAILY_05', 'ACTIVE', 'daily_upgrade_1', 'อัปเกรด 1 ครั้ง', 'อัปเกรดอุปกรณ์ 1 ครั้ง', 80, '/assets/images/missions/daily_upgrade.png', NOW(), NOW()),

-- Weekly Missions
(gen_random_uuid(), 'MIS_WEEKLY_01', 'ACTIVE', 'weekly_serve_200', 'เสิร์ฟ 200 จาน/สัปดาห์', 'เสิร์ฟลูกค้ารวม 200 จานในสัปดาห์นี้', 500, '/assets/images/missions/weekly_serve.png', NOW(), NOW()),
(gen_random_uuid(), 'MIS_WEEKLY_02', 'ACTIVE', 'weekly_revenue_50k', 'รายได้ 50K/สัปดาห์', 'ทำรายได้ 50,000 เหรียญในสัปดาห์นี้', 1000, '/assets/images/missions/weekly_revenue.png', NOW(), NOW()),
(gen_random_uuid(), 'MIS_WEEKLY_03', 'ACTIVE', 'weekly_score_20k', 'คะแนน 20K/สัปดาห์', 'สะสมคะแนน 20,000 ในสัปดาห์นี้', 800, '/assets/images/missions/weekly_score.png', NOW(), NOW()),
(gen_random_uuid(), 'MIS_WEEKLY_04', 'ACTIVE', 'weekly_vip_5', 'VIP 5 ราย/สัปดาห์', 'เสิร์ฟลูกค้า VIP 5 ราย', 600, '/assets/images/missions/weekly_vip.png', NOW(), NOW()),
(gen_random_uuid(), 'MIS_WEEKLY_05', 'ACTIVE', 'weekly_stage_3', 'เล่น 3 ด่าน/สัปดาห์', 'เล่นเกมครบ 3 ด่านต่างกัน', 400, '/assets/images/missions/weekly_stage.png', NOW(), NOW()),

-- One-time Missions
(gen_random_uuid(), 'MIS_ONCE_01', 'ACTIVE', 'tutorial_complete', 'เรียนจบแล้ว', 'ทำบทเรียนรู้จบสิ้นสุด', 200, '/assets/images/missions/tutorial.png', NOW(), NOW()),
(gen_random_uuid(), 'MIS_ONCE_02', 'ACTIVE', 'first_upgrade', 'อัปเกรดครั้งแรก', 'อัปเกรดอุปกรณ์ครั้งแรก', 150, '/assets/images/missions/first_upgrade.png', NOW(), NOW()),
(gen_random_uuid(), 'MIS_ONCE_03', 'ACTIVE', 'first_chaos', 'เจอความป่วนครั้งแรก', 'เจอและแก้ไขความป่วนครั้งแรก', 200, '/assets/images/missions/first_chaos.png', NOW(), NOW()),
(gen_random_uuid(), 'MIS_ONCE_04', 'ACTIVE', 'first_vip', 'ลูกค้า VIP คนแรก', 'เสิร์ฟลูกค้า VIP คนแรก', 300, '/assets/images/missions/first_vip.png', NOW(), NOW()),
(gen_random_uuid(), 'MIS_ONCE_05', 'ACTIVE', 'first_stage_clear', 'ผ่านด่านแรก', 'ผ่านด่าน "ตลาดนัดมือใหม่"', 500, '/assets/images/missions/first_stage.png', NOW(), NOW())

ON CONFLICT ("MissionKey") DO NOTHING;

-- ============================================
-- 3. PlayerStageProgress Defaults (Unlock Stage 1 for all)
-- ============================================

-- Auto-unlock stage 1 (market_novice) for all existing players
DO $$
DECLARE
    v_stage_pk uuid;
BEGIN
    SELECT "PK" INTO v_stage_pk FROM "Stages" WHERE "StageKey" = 'market_novice' AND "Status" = 'PUBLISHED';
    
    IF v_stage_pk IS NOT NULL THEN
        INSERT INTO "PlayerStageProgress" ("PK", "Code", "Status", "UserPK", "StagePK", "BestStars", "TotalStars", "BestNetProfit", "FirstCompletedDate", "LastPlayedDate", "CreatedDate", "UpdatedDate")
        SELECT 
            gen_random_uuid(),
            'PSP_' || substr(u."Id"::text, 1, 8) || '_' || substr(v_stage_pk::text, 1, 8),
            'UNLOCKED',
            u."Id",
            v_stage_pk,
            0,
            0,
            0,
            NULL,
            NULL,
            NOW(),
            NOW()
        FROM "Users" u
        WHERE u."IsSuspended" = false
        AND NOT EXISTS (
            SELECT 1 FROM "PlayerStageProgress" psp 
            WHERE psp."UserPK" = u."Id" AND psp."StagePK" = v_stage_pk
        );
        
        RAISE NOTICE 'Unlocked Stage 1 for % new players', SQL%ROWCOUNT;
    END IF;
END $$;

-- ============================================
-- Verify
-- ============================================

SELECT "AchievementKey", "Title", "TargetValue", "RewardCoins", "RewardDiamonds"
FROM "Achievements"
WHERE "Status" = 'ACTIVE'
ORDER BY "AchievementKey";

SELECT "MissionKey", "Title", "RewardCoins"
FROM "Missions"
WHERE "Status" = 'ACTIVE'
ORDER BY "MissionKey";

SELECT s."StageKey", psp."BestStars", psp."TotalStars", psp."BestNetProfit"
FROM "PlayerStageProgress" psp
JOIN "Stages" s ON s."PK" = psp."StagePK"
WHERE psp."Status" = 'ACTIVE'
ORDER BY s."SortOrder";