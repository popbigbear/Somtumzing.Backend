-- Seed data for Stages (ด่าน/พื้นที่ขาย) และ StageConfigs
-- Run this on production database

-- ============================================
-- 1. สร้าง Stages (ด่านหลัก)
-- ============================================

INSERT INTO "Stages" ("PK", "Code", "Status", "StageKey", "DisplayName", "BackgroundUrl", "SortOrder", "RequiredUnlockStars", "DefaultConfigVersion", "CreatedDate", "UpdatedDate")
VALUES
    (gen_random_uuid(), 'STG_001', 'PUBLISHED', 'market_novice', 'ตลาดนัดมือใหม่', '/assets/background/bg-run-road.jpg', 1, 0, 1, NOW(), NOW()),
    (gen_random_uuid(), 'STG_002', 'PUBLISHED', 'night_market', 'ตลาดกลางคืน', '/assets/background/bg-run-nightmarket.jpg', 2, 5, 1, NOW(), NOW()),
    (gen_random_uuid(), 'STG_003', 'PUBLISHED', 'festival_plaza', 'สนามเทศกาล', '/assets/background/bg-run-morlam.jpg', 3, 15, 1, NOW(), NOW()),
    (gen_random_uuid(), 'STG_004', 'PUBLISHED', 'tourist_zone', 'เขตท่องเที่ยว', '/assets/background/bg-run-soi.jpg', 4, 30, 1, NOW(), NOW()),
    (gen_random_uuid(), 'STG_005', 'PUBLISHED', 'vip_district', 'เขต VIP', '/assets/background/bg-run-football.jpg', 5, 50, 1, NOW(), NOW())
ON CONFLICT ("StageKey") DO NOTHING;

-- ============================================
-- 2. สร้าง StageConfigs สำหรับแต่ละ Stage (หลายเวอร์ชัน)
-- ============================================

-- Stage 1: ตลาดนัดมือใหม่ (market_novice) - Config v1
INSERT INTO "StageConfigs" ("PK", "Code", "Status", "StagePK", "ConfigVersion", "RulesetKey", "DurationSeconds", "TargetSalesAmount", "MaxTableCapacity", "DeliveryQueueLimit", "RawMaterialCostRate", "ChaosConfig", "PublishedDate", "CreatedDate", "UpdatedDate")
SELECT gen_random_uuid(), 'SC_001_v1', 'PUBLISHED', s."PK", 1, 'DEFAULT', 180, 5000, 4, 3, 0.30, 
    '{"enabled":true,"chaosChance":0.1,"maxActiveChaos":1,"chaosPool":["PAOTUNG_VISIT","IMPATIENT_CUSTOMER"]}'::jsonb,
    NOW(), NOW(), NOW()
FROM "Stages" s WHERE s."StageKey" = 'market_novice'
ON CONFLICT DO NOTHING;

-- Stage 1 - Config v2 (Harder)
INSERT INTO "StageConfigs" ("PK", "Code", "Status", "StagePK", "ConfigVersion", "RulesetKey", "DurationSeconds", "TargetSalesAmount", "MaxTableCapacity", "DeliveryQueueLimit", "RawMaterialCostRate", "ChaosConfig", "PublishedDate", "CreatedDate", "UpdatedDate")
SELECT gen_random_uuid(), 'SC_001_v2', 'PUBLISHED', s."PK", 2, 'HARD', 150, 7000, 4, 2, 0.35,
    '{"enabled":true,"chaosChance":0.2,"maxActiveChaos":2,"chaosPool":["PAOTUNG_VISIT","IMPATIENT_CUSTOMER","INGREDIENT_SHORTAGE"]}'::jsonb,
    NOW(), NOW(), NOW()
FROM "Stages" s WHERE s."StageKey" = 'market_novice'
ON CONFLICT DO NOTHING;

-- Stage 2: ตลาดกลางคืน (night_market) - Config v1
INSERT INTO "StageConfigs" ("PK", "Code", "Status", "StagePK", "ConfigVersion", "RulesetKey", "DurationSeconds", "TargetSalesAmount", "MaxTableCapacity", "DeliveryQueueLimit", "RawMaterialCostRate", "ChaosConfig", "PublishedDate", "CreatedDate", "UpdatedDate")
SELECT gen_random_uuid(), 'SC_002_v1', 'PUBLISHED', s."PK", 1, 'DEFAULT', 240, 15000, 6, 4, 0.25,
    '{"enabled":true,"chaosChance":0.15,"maxActiveChaos":2,"chaosPool":["PAOTUNG_VISIT","POWER_OUTAGE","VIP_CUSTOMER","HEAVY_RAIN"]}'::jsonb,
    NOW(), NOW(), NOW()
FROM "Stages" s WHERE s."StageKey" = 'night_market'
ON CONFLICT DO NOTHING;

-- Stage 2 - Config v2
INSERT INTO "StageConfigs" ("PK", "Code", "Status", "StagePK", "ConfigVersion", "RulesetKey", "DurationSeconds", "TargetSalesAmount", "MaxTableCapacity", "DeliveryQueueLimit", "RawMaterialCostRate", "ChaosConfig", "PublishedDate", "CreatedDate", "UpdatedDate")
SELECT gen_random_uuid(), 'SC_002_v2', 'PUBLISHED', s."PK", 2, 'HARD', 200, 20000, 6, 3, 0.30,
    '{"enabled":true,"chaosChance":0.25,"maxActiveChaos":3,"chaosPool":["PAOTUNG_VISIT","POWER_OUTAGE","VIP_CUSTOMER","HEAVY_RAIN","INGREDIENT_SHORTAGE"]}'::jsonb,
    NOW(), NOW(), NOW()
FROM "Stages" s WHERE s."StageKey" = 'night_market'
ON CONFLICT DO NOTHING;

-- Stage 3: สนามเทศกาล (festival_plaza) - Config v1
INSERT INTO "StageConfigs" ("PK", "Code", "Status", "StagePK", "ConfigVersion", "RulesetKey", "DurationSeconds", "TargetSalesAmount", "MaxTableCapacity", "DeliveryQueueLimit", "RawMaterialCostRate", "ChaosConfig", "PublishedDate", "CreatedDate", "UpdatedDate")
SELECT gen_random_uuid(), 'SC_003_v1', 'PUBLISHED', s."PK", 1, 'DEFAULT', 300, 50000, 8, 5, 0.20,
    '{"enabled":true,"chaosChance":0.2,"maxActiveChaos":3,"chaosPool":["TESSAKIT_MOVE_SHOP","HEALTH_INSPECTION","VIP_CUSTOMER","IMPATIENT_CUSTOMER"]}'::jsonb,
    NOW(), NOW(), NOW()
FROM "Stages" s WHERE s."StageKey" = 'festival_plaza'
ON CONFLICT DO NOTHING;

-- Stage 4: เขตท่องเที่ยว (tourist_zone) - Config v1
INSERT INTO "StageConfigs" ("PK", "Code", "Status", "StagePK", "ConfigVersion", "RulesetKey", "DurationSeconds", "TargetSalesAmount", "MaxTableCapacity", "DeliveryQueueLimit", "RawMaterialCostRate", "ChaosConfig", "PublishedDate", "CreatedDate", "UpdatedDate")
SELECT gen_random_uuid(), 'SC_004_v1', 'PUBLISHED', s."PK", 1, 'DEFAULT', 300, 100000, 10, 6, 0.18,
    '{"enabled":true,"chaosChance":0.2,"maxActiveChaos":3,"chaosPool":["TESSAKIT_MOVE_SHOP","HEALTH_INSPECTION","VIP_CUSTOMER","HEAVY_RAIN","INGREDIENT_SHORTAGE","POWER_OUTAGE"]}'::jsonb,
    NOW(), NOW(), NOW()
FROM "Stages" s WHERE s."StageKey" = 'tourist_zone'
ON CONFLICT DO NOTHING;

-- Stage 5: เขต VIP (vip_district) - Config v1
INSERT INTO "StageConfigs" ("PK", "Code", "Status", "StagePK", "ConfigVersion", "RulesetKey", "DurationSeconds", "TargetSalesAmount", "MaxTableCapacity", "DeliveryQueueLimit", "RawMaterialCostRate", "ChaosConfig", "PublishedDate", "CreatedDate", "UpdatedDate")
SELECT gen_random_uuid(), 'SC_005_v1', 'PUBLISHED', s."PK", 1, 'DEFAULT', 300, 250000, 12, 8, 0.15,
    '{"enabled":true,"chaosChance":0.3,"maxActiveChaos":4,"chaosPool":["TESSAKIT_MOVE_SHOP","HEALTH_INSPECTION","VIP_CUSTOMER","HEAVY_RAIN","INGREDIENT_SHORTAGE","POWER_OUTAGE","IMPATIENT_CUSTOMER"]}'::jsonb,
    NOW(), NOW(), NOW()
FROM "Stages" s WHERE s."StageKey" = 'vip_district'
ON CONFLICT DO NOTHING;

-- ============================================
-- 3. สร้าง PlayerStageProgress เริ่มต้นสำหรับผู้เล่นใหม่ (Auto-unlock Stage 1)
-- ============================================

-- Trigger function สำหรับ auto-unlock stage 1 เมื่อมี user ใหม่
-- (Optional: รัน manually หรือเพิ่ม trigger ใน DB)

-- ============================================
-- Verify
-- ============================================

SELECT 
    s."StageKey",
    s."DisplayName",
    s."BackgroundUrl",
    s."SortOrder",
    s."RequiredUnlockStars",
    COUNT(sc."PK") as config_count
FROM "Stages" s
LEFT JOIN "StageConfigs" sc ON sc."StagePK" = s."PK" AND sc."Status" = 'PUBLISHED'
WHERE s."Status" = 'PUBLISHED'
GROUP BY s."PK", s."StageKey", s."DisplayName", s."BackgroundUrl", s."SortOrder", s."RequiredUnlockStars"
ORDER BY s."SortOrder";

SELECT 
    s."StageKey",
    sc."ConfigVersion",
    sc."RulesetKey",
    sc."DurationSeconds",
    sc."TargetSalesAmount",
    sc."MaxTableCapacity",
    sc."DeliveryQueueLimit",
    sc."RawMaterialCostRate"
FROM "StageConfigs" sc
JOIN "Stages" s ON s."PK" = sc."StagePK"
WHERE s."Status" = 'PUBLISHED' AND sc."Status" = 'PUBLISHED'
ORDER BY s."SortOrder", sc."ConfigVersion";