-- Seed data for SabotageCards (ความป่วน/การ์ดซาบอตาจ/Modifiers)
-- Run this on production database

-- ============================================
-- SabotageCards - Modifiers สำหรับระบบความป่วน
-- RulesetKey: DEFAULT (ใช้กับทุกด่านที่ไม่ระบุ ruleset เฉพาะ)
-- ============================================

INSERT INTO "SabotageCards" ("PK", "Code", "Status", "CardKey", "DisplayName", "Kind", "Tier", "EnergyCostPct", "EffectDurationSeconds", "CounterActionCode", "EffectConfig", "RulesetKey", "ImageUrl", "CreatedDate", "UpdatedDate")
VALUES
-- Tier 1: ความป่วนเบา (ใช้พลังงานน้อย ระยะสั้น)
(gen_random_uuid(), 'SAB_001', 'PUBLISHED', 'fly_swarm', 'ฝูงแมลงวันบุกครก', 'distraction', 1, 0.10, 15, 'SWAT_FLIES', 
 '{"description":"แมลงวันล้อมรอบครก ลูกค้าเดินเข้ามาช้าลง","customerSpeedMultiplier":0.7,"customerPatienceMultiplier":0.8}'::jsonb,
 'DEFAULT', '/assets/images/modifiers/fly_swarm.png', NOW(), NOW()),

(gen_random_uuid(), 'SAB_002', 'PUBLISHED', 'sudden_rain', 'ฝนตกทะลัก', 'environment', 1, 0.15, 20, 'USE_UMBRELLA',
 '{"description":"ฝนตกทะลัก ลูกค้าลดลงชั่วคราว","customerSpawnRateMultiplier":0.5,"duration":20}'::jsonb,
 'DEFAULT', '/assets/images/modifiers/sudden_rain.png', NOW(), NOW()),

(gen_random_uuid(), 'SAB_003', 'PUBLISHED', 'power_flicker', 'ไฟค้างคืนดับดวง', 'environment', 1, 0.10, 10, 'RESET_BREAKER',
 '{"description":"ไฟดับชั่วคราว ทำให้มองไม่ชัด","visibilityReduction":0.4,"mistakeChanceIncrease":0.15}'::jsonb,
 'DEFAULT', '/assets/images/modifiers/power_flicker.png', NOW(), NOW()),

(gen_random_uuid(), 'SAB_004', 'PUBLISHED', 'ingredient_spoil', 'วัตถุดิบเสีย', 'resource', 1, 0.20, 30, 'REPLACE_INGREDIENT',
 '{"description":"วัตถุดิบหลักเสีย ต้องเปลี่ยนใหม่","affectedIngredient":"random","replacementCost":50}'::jsonb,
 'DEFAULT', '/assets/images/modifiers/ingredient_spoil.png', NOW(), NOW()),

(gen_random_uuid(), 'SAB_005', 'PUBLISHED', 'rush_hour', 'ลูกค้ามาซ้อน', 'customer', 1, 0.15, 25, 'PRIORITIZE_ORDERS',
 '{"description":"ลูกค้ามาแห่พร้อมกัน คิวยาวขึ้น","customerSpawnRateMultiplier":2.0,"patienceDrainMultiplier":1.5}'::jsonb,
 'DEFAULT', '/assets/images/modifiers/rush_hour.png', NOW(), NOW()),

-- Tier 2: ความป่วนปานกลาง (ใช้พลังงานปานกลาง ระยะกลาง)
(gen_random_uuid(), 'SAB_006', 'PUBLISHED', 'health_inspection', 'เจ้าหน้าที่ตรวจสอบ', 'penalty', 2, 0.25, 40, 'SHOW_CERTIFICATE',
 '{"description":"เจ้าหน้าตรวจสอบสุขอนามัย","fineIfFail":200,"reputationPenalty":10,"passChance":0.7}'::jsonb,
 'DEFAULT', '/assets/images/modifiers/health_inspection.png', NOW(), NOW()),

(gen_random_uuid(), 'SAB_007', 'PUBLISHED', 'competitor_sabotage', 'คู่แข่งทำลาย', 'direct', 2, 0.30, 30, 'REPORT_AUTHORITIES',
 '{"description":"คู่แข่งมาทำลายครก","damagePercent":0.2,"repairCost":150,"reputationLoss":5}'::jsonb,
 'DEFAULT', '/assets/images/modifiers/competitor_sabotage.png', NOW(), NOW()),

(gen_random_uuid(), 'SAB_008', 'PUBLISHED', 'equipment_jam', 'อุปกรณ์ขัดข้อง', 'equipment', 2, 0.20, 35, 'REPAIR_TOOL',
 '{"description":"เครื่องบด/เตาเสียหาย","affectedStation":"random","repairTime":35,"repairCost":100}'::jsonb,
 'DEFAULT', '/assets/images/modifiers/equipment_jam.png', NOW(), NOW()),

(gen_random_uuid(), 'SAB_009', 'PUBLISHED', 'vip_critic', 'นักวิจารณ์อาหาร', 'customer', 2, 0.35, 45, 'SERVE_PERFECT',
 '{"description":"นักวิจารณ์ชื่อดังมาลองชิม","requiredAccuracy":0.95,"rewardMultiplier":3.0,"penaltyMultiplier":2.0}'::jsonb,
 'DEFAULT', '/assets/images/modifiers/vip_critic.png', NOW(), NOW()),

(gen_random_uuid(), 'SAB_010', 'PUBLISHED', 'delivery_delay', 'ส่งของช้า', 'logistics', 2, 0.15, 50, 'EXPEDITE_SHIPPING',
 '{"description":"วัตถุดิบส่งมาช้า","ingredientShortage":["random"],"shortageDuration":50}'::jsonb,
 'DEFAULT', '/assets/images/modifiers/delivery_delay.png', NOW(), NOW()),

-- Tier 3: ความป่วนหนัก (ใช้พลังงานมาก ระยะยาว ผลกระทบร้ายแรง)
(gen_random_uuid(), 'SAB_011', 'PUBLISHED', 'tessakit_move', 'เทศกิจขอให้ย้าย', 'event', 3, 0.40, 60, 'NEGOTIATE_STAY',
 '{"description":"เทศกิจเมืองขอให้ย้ายร้าน","moveCost":500,"refusePenalty":1000,"reputationLoss":20}'::jsonb,
 'DEFAULT', '/assets/images/modifiers/tessakit_move.png', NOW(), NOW()),

(gen_random_uuid(), 'SAB_012', 'PUBLISHED', 'fire_outbreak', 'ไฟไหม้ครก', 'disaster', 3, 0.50, 60, 'USE_EXTINGUISHER',
 '{"description":"ครกเริ่มไฟ ต้องดับด่วน","damagePercent":0.4,"repairCost":800,"downtime":60}'::jsonb,
 'DEFAULT', '/assets/images/modifiers/fire_outbreak.png', NOW(), NOW()),

(gen_random_uuid(), 'SAB_013', 'PUBLISHED', 'supply_chain_cut', 'ห่วงโซ่อุปทานขาด', 'resource', 3, 0.30, 120, 'FIND_ALTERNATE_SUPPLIER',
 '{"description":"ซัพพลายเออร์หลักปิดตัวลง","allIngredientCostMultiplier":2.0,"duration":120}'::jsonb,
 'DEFAULT', '/assets/images/modifiers/supply_chain_cut.png', NOW(), NOW()),

(gen_random_uuid(), 'SAB_014', 'PUBLISHED', 'viral_bad_review', 'รีวิวเชิงลบไวรัล', 'reputation', 3, 0.25, 90, 'RESPOND_PROFESSIONALLY',
 '{"description":"ลูกค้ารีวิวแย่ไวรัล","reputationLoss":30,"customerSpawnRateMultiplier":0.6,"duration":90}'::jsonb,
 'DEFAULT', '/assets/images/modifiers/viral_bad_review.png', NOW(), NOW()),

(gen_random_uuid(), 'SAB_015', 'PUBLISHED', 'festival_competition', 'แข่งขันเทศกาล', 'event', 3, 0.45, 60, 'WIN_COMPETITION',
 '{"description":"มีงานแข่งขันทำส้มตำ","entryFee":200,"winReward":2000,"losePenalty":500}'::jsonb,
 'DEFAULT', '/assets/images/modifiers/festival_competition.png', NOW(), NOW()),

-- Special: Counter cards (Tier 0 - ใช้ตอบโต้ฟรี)
(gen_random_uuid(), 'SAB_016', 'PUBLISHED', 'fly_swatter', 'ไม้ไล่แมลง', 'counter', 0, 0.00, 0, 'SWAT_FLIES',
 '{"description":"ไม้ไล่แมลง - ตอบโต้ฝูงแมลงวัน","counters":["fly_swarm"],"effect":"immune_fly_swarm"}'::jsonb,
 'DEFAULT', '/assets/images/modifiers/fly_swatter.png', NOW(), NOW()),

(gen_random_uuid(), 'SAB_017', 'PUBLISHED', 'umbrella', 'ร่มกันฝน', 'counter', 0, 0.00, 0, 'USE_UMBRELLA',
 '{"description":"ร่ม - ตอบโต้ฝนตกทะลัก","counters":["sudden_rain"],"effect":"immune_sudden_rain"}'::jsonb,
 'DEFAULT', '/assets/images/modifiers/umbrella.png', NOW(), NOW()),

(gen_random_uuid(), 'SAB_018', 'PUBLISHED', 'generator', 'เครื่องปั่นไฟ', 'counter', 0, 0.00, 0, 'RESET_BREAKER',
 '{"description":"เครื่องปั่นไฟสำรอง - ตอบโต้ไฟดับ","counters":["power_flicker"],"effect":"immune_power_flicker"}'::jsonb,
 'DEFAULT', '/assets/images/modifiers/generator.png', NOW(), NOW()),

(gen_random_uuid(), 'SAB_019', 'PUBLISHED', 'spare_parts', 'อะไหล่สำรอง', 'counter', 0, 0.00, 0, 'REPAIR_TOOL',
 '{"description":"อะไหล่สำรอง - ตอบโต้อุปกรณ์ขัดข้อง","counters":["equipment_jam"],"effect":"instant_repair"}'::jsonb,
 'DEFAULT', '/assets/images/modifiers/spare_parts.png', NOW(), NOW()),

(gen_random_uuid(), 'SAB_020', 'PUBLISHED', 'insurance', 'ประกันภัยครก', 'counter', 0, 0.00, 0, 'CLAIM_INSURANCE',
 '{"description":"ประกันภัย - ลดความเสียหายจากไฟ/คู่แข่ง","counters":["fire_outbreak","competitor_sabotage"],"effect":"reduce_damage_50pct"}'::jsonb,
 'DEFAULT', '/assets/images/modifiers/insurance.png', NOW(), NOW())

ON CONFLICT ("RulesetKey", "CardKey") DO NOTHING;

-- ============================================
-- Hard Ruleset (สำหรับด่าน Hard)
-- ============================================

INSERT INTO "SabotageCards" ("PK", "Code", "Status", "CardKey", "DisplayName", "Kind", "Tier", "EnergyCostPct", "EffectDurationSeconds", "CounterActionCode", "EffectConfig", "RulesetKey", "ImageUrl", "CreatedDate", "UpdatedDate")
VALUES
(gen_random_uuid(), 'SAB_H001', 'PUBLISHED', 'toxic_fumes', 'ไอพิษลึกลับ', 'environment', 2, 0.30, 40, 'USE_MASK',
 '{"description":"ไอพิษรั่วไหล ลูกค้าหนีทั้งฝูง","customerSpeedMultiplier":0.5,"customerPatienceMultiplier":0.5,"damagePerSecond":2}'::jsonb,
 'HARD', '/assets/images/modifiers/toxic_fumes.png', NOW(), NOW()),

(gen_random_uuid(), 'SAB_H002', 'PUBLISHED', 'rat_infestation', 'หนูรบกวน', 'distraction', 2, 0.25, 35, 'SET_TRAPS',
 '{"description":"หนูวิ่งรุกรานครก กินวัตถุดิบ","ingredientLossPerSecond":1,"mistakeChanceIncrease":0.2}'::jsonb,
 'HARD', '/assets/images/modifiers/rat_infestation.png', NOW(), NOW()),

(gen_random_uuid(), 'SAB_H003', 'PUBLISHED', 'gas_leak', 'ก๊าซรั่ว', 'disaster', 3, 0.40, 50, 'SHUT_OFF_VALVE',
 '{"description":"ก๊าซรั่ว ต้องปิดวาล์วด่วน","evacuationTime":30,"explosionDamage":0.6}'::jsonb,
 'HARD', '/assets/images/modifiers/gas_leak.png', NOW(), NOW()),

(gen_random_uuid(), 'SAB_H004', 'PUBLISHED', 'blackout', 'ไฟดับหมดเมือง', 'environment', 3, 0.35, 60, 'EMERGENCY_LIGHTS',
 '{"description":"ไฟดับหมดเมือง มองไม่เห็นอะไรเลย","visibilityReduction":0.9,"duration":60,"mistakeChanceIncrease":0.3}'::jsonb,
 'HARD', '/assets/images/modifiers/blackout.png', NOW(), NOW()),

(gen_random_uuid(), 'SAB_H005', 'PUBLISHED', 'food_poisoning', 'มักอาหาร', 'penalty', 3, 0.50, 120, 'CALL_AMBULANCE',
 '{"description":"ลูกค้ามักอาหาร โดนปิดร้านชั่วคราว","shutdownDuration":120,"fine":1000,"reputationLoss":50}'::jsonb,
 'HARD', '/assets/images/modifiers/food_poisoning.png', NOW(), NOW())

ON CONFLICT ("RulesetKey", "CardKey") DO NOTHING;

-- ============================================
-- Festival Ruleset (สำหรับเทศกาล)
-- ============================================

INSERT INTO "SabotageCards" ("PK", "Code", "Status", "CardKey", "DisplayName", "Kind", "Tier", "EnergyCostPct", "EffectDurationSeconds", "CounterActionCode", "EffectConfig", "RulesetKey", "ImageUrl", "CreatedDate", "UpdatedDate")
VALUES
(gen_random_uuid(), 'SAB_F001', 'PUBLISHED', 'fireworks_malfunction', 'พลุระเบิดผิดปกติ', 'event', 2, 0.20, 30, 'EVACUATE_CROWD',
 '{"description":"พลุปล่อยผิดปกติ สร้างความวิตกกังวล","customerPatienceMultiplier":0.6,"mistakeChanceIncrease":0.15}'::jsonb,
 'FESTIVAL', '/assets/images/modifiers/fireworks_malfunction.png', NOW(), NOW()),

(gen_random_uuid(), 'SAB_F002', 'PUBLISHED', 'parade_blockade', 'ขบวนแห่ปิดถนน', 'logistics', 2, 0.25, 45, 'FIND_DETOUR',
 '{"description":"ขบวนแห่ปิดถนนหน้าร้าน ส่งของไม่ถึง","ingredientShortage":["all"],"shortageDuration":45}'::jsonb,
 'FESTIVAL', '/assets/images/modifiers/parade_blockade.png', NOW(), NOW()),

(gen_random_uuid(), 'SAB_F003', 'PUBLISHED', 'vip_guest', 'แขกพิเศษมาชิม', 'customer', 3, 0.40, 60, 'IMPRESS_VIP',
 '{"description":"เซเลบริที้/ผู้มีอิทธิพลมาลองชิม","requiredAccuracy":0.98,"rewardMultiplier":5.0,"penaltyMultiplier":3.0}'::jsonb,
 'FESTIVAL', '/assets/images/modifiers/vip_guest.png', NOW(), NOW()),

(gen_random_uuid(), 'SAB_F004', 'PUBLISHED', 'stage_collapse', 'เวทีพังทลาย', 'disaster', 3, 0.45, 60, 'RESCUE_GUESTS',
 '{"description":"เวทีข้างเคียงพัง ทำลายบรรยากาศ","reputationLoss":20,"customerSpawnRateMultiplier":0.4,"duration":60}'::jsonb,
 'FESTIVAL', '/assets/images/modifiers/stage_collapse.png', NOW(), NOW()),

(gen_random_uuid(), 'SAB_F005', 'PUBLISHED', 'lucky_draw', 'ลุ้นรางวัลโชคดี', 'event', 1, 0.10, 20, 'DRAW_PRIZE',
 '{"description":"จับฉลากรางวัล โชคดีได้ของรางวัล","winChance":0.3,"rewardCoins":500,"rewardDiamonds":10}'::jsonb,
 'FESTIVAL', '/assets/images/modifiers/lucky_draw.png', NOW(), NOW())

ON CONFLICT ("RulesetKey", "CardKey") DO NOTHING;