-- Seed data for SabotageCards (ความป่วน/การ์ดซาบอตาจ/Modifiers)
-- Run this on production database

-- ============================================
-- SabotageCards - Modifiers สำหรับระบบความป่วน
-- RulesetKey: DEFAULT (ใช้กับทุกด่านที่ไม่ระบุ ruleset เฉพาะ)
-- ============================================

INSERT INTO "SabotageCards" ("PK", "Code", "Status", "CardKey", "DisplayName", "Kind", "Tier", "EnergyCostPct", "EffectDurationSeconds", "CounterActionCode", "EffectConfig", "RulesetKey", "CreatedDate", "UpdatedDate")
VALUES
-- Tier 1: ความป่วนเบา (ใช้พลังงานน้อย ระยะสั้น)
(gen_random_uuid(), 'SAB_001', 'PUBLISHED', 'fly_swarm', 'ฝูงแมลงวันบุกครก', 'distraction', 1, 0.10, 15, 'SWAT_FLIES', 
 '{"description":"แมลงวันล้อมรอบครก ลูกค้าเดินเข้ามาช้าลง","customerSpeedMultiplier":0.7,"customerPatienceMultiplier":0.8}'::jsonb,
 'DEFAULT', NOW(), NOW()),

(gen_random_uuid(), 'SAB_002', 'PUBLISHED', 'sudden_rain', 'ฝนตกทะลัก', 'environment', 1, 0.15, 20, 'USE_UMBRELLA',
 '{"description":"ฝนตกทะลัก ลูกค้าลดลงชั่วคราว","customerSpawnRateMultiplier":0.5,"duration":20}'::jsonb,
 'DEFAULT', NOW(), NOW()),

(gen_random_uuid(), 'SAB_003', 'PUBLISHED', 'power_flicker', 'ไฟค้างคืนดับดวง', 'environment', 1, 0.10, 10, 'RESET_BREAKER',
 '{"description":"ไฟดับชั่วคราว ทำให้มองไม่ชัด","visibilityReduction":0.4,"mistakeChanceIncrease":0.15}'::jsonb,
 'DEFAULT', NOW(), NOW()),

(gen_random_uuid(), 'SAB_004', 'PUBLISHED', 'ingredient_spoil', 'วัตถุดิบเสีย', 'resource', 1, 0.20, 30, 'REPLACE_INGREDIENT',
 '{"description":"วัตถุดิบหลักเสีย ต้องเปลี่ยนใหม่","affectedIngredient":"random","replacementCost":50}'::jsonb,
 'DEFAULT', NOW(), NOW()),

(gen_random_uuid(), 'SAB_005', 'PUBLISHED', 'rush_hour', 'ลูกค้ามาซ้อน', 'customer', 1, 0.15, 25, 'PRIORITIZE_ORDERS',
 '{"description":"ลูกค้ามาแห่พร้อมกัน คิวยาวขึ้น","customerSpawnRateMultiplier":2.0,"patienceDrainMultiplier":1.5}'::jsonb,
 'DEFAULT', NOW(), NOW()),

-- Tier 2: ความป่วนปานกลาง (ใช้พลังงานปานกลาง ระยะกลาง)
(gen_random_uuid(), 'SAB_006', 'PUBLISHED', 'health_inspection', 'เจ้าหน้าที่ตรวจสอบ', 'penalty', 2, 0.25, 40, 'SHOW_CERTIFICATE',
 '{"description":"เจ้าหน้าตรวจสอบสุขอนามัย","fineIfFail":200,"reputationPenalty":10,"passChance":0.7}'::jsonb,
 'DEFAULT', NOW(), NOW()),

(gen_random_uuid(), 'SAB_007', 'PUBLISHED', 'competitor_sabotage', 'คู่แข่งทำลาย', 'direct', 2, 0.30, 30, 'REPORT_AUTHORITIES',
 '{"description":"คู่แข่งมาทำลายครก","damagePercent":0.2,"repairCost":150,"reputationLoss":5}'::jsonb,
 'DEFAULT', NOW(), NOW()),

(gen_random_uuid(), 'SAB_008', 'PUBLISHED', 'equipment_jam', 'อุปกรณ์ขัดข้อง', 'equipment', 2, 0.20, 35, 'REPAIR_TOOL',
 '{"description":"เครื่องบด/เตาเสียหาย","affectedStation":"random","repairTime":35,"repairCost":100}'::jsonb,
 'DEFAULT', NOW(), NOW()),

(gen_random_uuid(), 'SAB_009', 'PUBLISHED', 'vip_critic', 'นักวิจารณ์อาหาร', 'customer', 2, 0.35, 45, 'SERVE_PERFECT',
 '{"description":"นักวิจารณ์ชื่อดังมาลองชิม","requiredAccuracy":0.95,"rewardMultiplier":3.0,"penaltyMultiplier":2.0}'::jsonb,
 'DEFAULT', NOW(), NOW()),

(gen_random_uuid(), 'SAB_010', 'PUBLISHED', 'delivery_delay', 'ส่งของช้า', 'logistics', 2, 0.15, 50, 'EXPEDITE_SHIPPING',
 '{"description":"วัตถุดิบส่งมาช้า","ingredientShortage":["random"],"shortageDuration":50}'::jsonb,
 'DEFAULT', NOW(), NOW()),

-- Tier 3: ความป่วนหนัก (ใช้พลังงานมาก ระยะยาว ผลกระทบร้ายแรง)
(gen_random_uuid(), 'SAB_011', 'PUBLISHED', 'tessakit_move', 'เทศกิจขอให้ย้าย', 'event', 3, 0.40, 60, 'NEGOTIATE_STAY',
 '{"description":"เทศกิจเมืองขอให้ย้ายร้าน","moveCost":500,"refusePenalty":1000,"reputationLoss":20}'::jsonb,
 'DEFAULT', NOW(), NOW()),

(gen_random_uuid(), 'SAB_012', 'PUBLISHED', 'fire_outbreak', 'ไฟไหม้ครก', 'disaster', 3, 0.50, 60, 'USE_EXTINGUISHER',
 '{"description":"ครกเริ่มไฟ ต้องดับด่วน","damagePercent":0.4,"repairCost":800,"downtime":60}'::jsonb,
 'DEFAULT', NOW(), NOW()),

(gen_random_uuid(), 'SAB_013', 'PUBLISHED', 'supply_chain_cut', 'ห่วงโซ่อุปทานขาด', 'resource', 3, 0.30, 120, 'FIND_ALTERNATE_SUPPLIER',
 '{"description":"ซัพพลายเออร์หลักปิดตัวลง","allIngredientCostMultiplier":2.0,"duration":120}'::jsonb,
 'DEFAULT', NOW(), NOW()),

(gen_random_uuid(), 'SAB_014', 'PUBLISHED', 'viral_bad_review', 'รีวิวเชิงลบไวรัล', 'reputation', 3, 0.25, 90, 'RESPOND_PROFESSIONALLY',
 '{"description":"ลูกค้ารีวิวแย่ไวรัล","reputationLoss":30,"customerSpawnRateMultiplier":0.6,"duration":90}'::jsonb,
 'DEFAULT', NOW(), NOW()),

(gen_random_uuid(), 'SAB_015', 'PUBLISHED', 'festival_competition', 'แข่งขันเทศกาล', 'event', 3, 0.45, 60, 'WIN_COMPETITION',
 '{"description":"มีงานแข่งขันทำส้มตำ","entryFee":200,"winReward":2000,"losePenalty":500}'::jsonb,
 'DEFAULT', NOW(), NOW()),

-- Special: Counter cards (Tier 0 - ใช้ตอบโต้ฟรี)
(gen_random_uuid(), 'SAB_016', 'PUBLISHED', 'fly_swatter', 'ไม้ไล่แมลง', 'counter', 0, 0.00, 0, 'SWAT_FLIES',
 '{"description":"ไม้ไล่แมลง - ตอบโต้ฝูงแมลงวัน","counters":["fly_swarm"],"effect":"immune_fly_swarm"}'::jsonb,
 'DEFAULT', NOW(), NOW()),

(gen_random_uuid(), 'SAB_017', 'PUBLISHED', 'umbrella', 'ร่มกันฝน', 'counter', 0, 0.00, 0, 'USE_UMBRELLA',
 '{"description":"ร่ม - ตอบโต้ฝนตกทะลัก","counters":["sudden_rain"],"effect":"immune_sudden_rain"}'::jsonb,
 'DEFAULT', NOW(), NOW()),

(gen_random_uuid(), 'SAB_018', 'PUBLISHED', 'generator', 'เครื่องปั่นไฟ', 'counter', 0, 0.00, 0, 'RESET_BREAKER',
 '{"description":"เครื่องปั่นไฟสำรอง - ตอบโต้ไฟดับ","counters":["power_flicker"],"effect":"immune_power_flicker"}'::jsonb,
 'DEFAULT', NOW(), NOW()),

(gen_random_uuid(), 'SAB_019', 'PUBLISHED', 'spare_parts', 'อะไหล่สำรอง', 'counter', 0, 0.00, 0, 'REPAIR_TOOL',
 '{"description":"อะไหล่สำรอง - ตอบโต้อุปกรณ์ขัดข้อง","counters":["equipment_jam"],"effect":"instant_repair"}'::jsonb,
 'DEFAULT', NOW(), NOW()),

(gen_random_uuid(), 'SAB_020', 'PUBLISHED', 'insurance', 'ประกันภัยครก', 'counter', 0, 0.00, 0, 'CLAIM_INSURANCE',
 '{"description":"ประกันภัย - ลดความเสียหายจากไฟ/คู่แข่ง","counters":["fire_outbreak","competitor_sabotage"],"effect":"reduce_damage_50pct"}'::jsonb,
 'DEFAULT', NOW(), NOW())

ON CONFLICT ("RulesetKey", "CardKey") DO NOTHING;

-- ============================================
-- Hard Ruleset (สำหรับด่าน Hard)
-- ============================================

INSERT INTO "SabotageCards" ("PK", "Code", "Status", "CardKey", "DisplayName", "Kind", "Tier", "EnergyCostPct", "EffectDurationSeconds", "CounterActionCode", "EffectConfig", "RulesetKey", "CreatedDate", "UpdatedDate")
VALUES
-- Hard versions - stronger effects
(gen_random_uuid(), 'SAB_H01', 'PUBLISHED', 'fly_swarm', 'ฝูงแมลงวันบุกครก (Hard)', 'distraction', 1, 0.15, 25, 'SWAT_FLIES',
 '{"description":"แมลงวันล้อมรอบครกหนักขึ้น","customerSpeedMultiplier":0.5,"customerPatienceMultiplier":0.6}'::jsonb,
 'HARD', NOW(), NOW()),

(gen_random_uuid(), 'SAB_H02', 'PUBLISHED', 'sudden_rain', 'ฝนตกหนัก (Hard)', 'environment', 1, 0.20, 30, 'USE_UMBRELLA',
 '{"description":"ฝนตกหนักมาก","customerSpawnRateMultiplier":0.3,"duration":30}'::jsonb,
 'HARD', NOW(), NOW()),

(gen_random_uuid(), 'SAB_H03', 'PUBLISHED', 'health_inspection', 'เจ้าหน้าตรวจเข้มงวด (Hard)', 'penalty', 2, 0.35, 60, 'SHOW_CERTIFICATE',
 '{"description":"เจ้าหน้าตรวจเข้มงวดมาก","fineIfFail":500,"reputationPenalty":20,"passChance":0.4}'::jsonb,
 'HARD', NOW(), NOW()),

(gen_random_uuid(), 'SAB_H04', 'PUBLISHED', 'tessakit_move', 'เทศกิจขอให้ย้าย (Hard)', 'event', 3, 0.50, 90, 'NEGOTIATE_STAY',
 '{"description":"เทศกิจเมืองบังคับย้าย","moveCost":1000,"refusePenalty":2000,"reputationLoss":40}'::jsonb,
 'HARD', NOW(), NOW()),

(gen_random_uuid(), 'SAB_H05', 'PUBLISHED', 'fire_outbreak', 'ไฟไหม้ใหญ่ (Hard)', 'disaster', 3, 0.60, 90, 'USE_EXTINGUISHER',
 '{"description":"ไฟไหม้ใหญ่รุนแรง","damagePercent":0.6,"repairCost":1500,"downtime":90}'::jsonb,
 'HARD', NOW(), NOW()),

(gen_random_uuid(), 'SAB_H06', 'PUBLISHED', 'supply_chain_cut', 'ห่วงโซ่ขาดสนิท (Hard)', 'resource', 3, 0.40, 180, 'FIND_ALTERNATE_SUPPLIER',
 '{"description":"วัตถุดิบทุกชนิดหาย","allIngredientCostMultiplier":3.0,"duration":180}'::jsonb,
 'HARD', NOW(), NOW())

ON CONFLICT ("RulesetKey", "CardKey") DO NOTHING;

-- ============================================
-- Festival Ruleset (สำหรับเทศกาล)
-- ============================================

INSERT INTO "SabotageCards" ("PK", "Code", "Status", "CardKey", "DisplayName", "Kind", "Tier", "EnergyCostPct", "EffectDurationSeconds", "CounterActionCode", "EffectConfig", "RulesetKey", "CreatedDate", "UpdatedDate")
VALUES
(gen_random_uuid(), 'SAB_F01', 'PUBLISHED', 'vip_critic', 'นักวิจารณ์อาหาร (Festival)', 'customer', 2, 0.30, 60, 'SERVE_PERFECT',
 '{"description":"นักวิจารณ์มาชิมในเทศกาล","requiredAccuracy":0.9,"rewardMultiplier":5.0,"penaltyMultiplier":3.0}'::jsonb,
 'FESTIVAL', NOW(), NOW()),

(gen_random_uuid(), 'SAB_F02', 'PUBLISHED', 'festival_competition', 'แข่งขันทำส้มตำ (Festival)', 'event', 3, 0.40, 60, 'WIN_COMPETITION',
 '{"description":"รอบชิงชนะเลิศเทศกาล","entryFee":500,"winReward":5000,"losePenalty":1000}'::jsonb,
 'FESTIVAL', NOW(), NOW()),

(gen_random_uuid(), 'SAB_F03', 'PUBLISHED', 'celebrity_visit', 'ดารามาเยี่ยมชม', 'customer', 2, 0.25, 45, 'VIP_SERVICE',
 '{"description":"ดาราชื่อดังมากิน","tipMultiplier":10.0,"reputationGain":15}'::jsonb,
 'FESTIVAL', NOW(), NOW())

ON CONFLICT ("RulesetKey", "CardKey") DO NOTHING;

-- ============================================
-- Verify
-- ============================================

SELECT "RulesetKey", "CardKey", "DisplayName", "Kind", "Tier", "EnergyCostPct", "EffectDurationSeconds", "CounterActionCode"
FROM "SabotageCards"
WHERE "Status" = 'PUBLISHED'
ORDER BY "RulesetKey", "Tier", "CardKey";