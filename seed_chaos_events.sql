-- ============================================
-- Chaos Event Definitions - อุปสรรคในเกม
-- Run this on production database
-- ============================================

-- 1. เทศกิจมาให้ย้ายร้าน (Tessakit forces shop move)
INSERT INTO "ChaosEventDefinitions" ("PK", "Code", "Status", "EventKey", "DisplayName", "TriggerConfig", "ResponseWindowSeconds", "AllowedActions", "FailureEffects", "ActiveEffects", "RulesetKey", "CreatedDate", "UpdatedDate")
VALUES (
    gen_random_uuid(), 'CHAOS_TESSAKIT_MOVE', 'PUBLISHED',
    'TESSAKIT_MOVE_SHOP',
    'เทศกิจมาให้ย้ายร้าน',
    '{"type":"customer_count","interval":8,"chance":0.3}'::jsonb,
    15.000,
    '["move_shop","pay_fee"]'::jsonb,
    '{"coins":-100,"reputation":-5}'::jsonb,
    '{"customer_patience":0.7,"sabotageCardKey":"tessakit_move"}'::jsonb,
    'DEFAULT',
    NOW(), NOW()
) ON CONFLICT DO NOTHING;

-- 2. ป่าตุงมาเยี่ยม (Paotung visits - scan required)
INSERT INTO "ChaosEventDefinitions" ("PK", "Code", "Status", "EventKey", "DisplayName", "TriggerConfig", "ResponseWindowSeconds", "AllowedActions", "FailureEffects", "ActiveEffects", "RulesetKey", "CreatedDate", "UpdatedDate")
VALUES (
    gen_random_uuid(), 'CHAOS_PAOTUNG_VISIT', 'PUBLISHED',
    'PAOTUNG_VISIT',
    'ป่าตุงมาเยี่ยม ต้องสแกน',
    '{"type":"customer_count","interval":5,"chance":0.25}'::jsonb,
    10.000,
    '["scan","ignore"]'::jsonb,
    '{"coins":-50,"energy":-1}'::jsonb,
    '{"bonus_coins":100}'::jsonb,
    'DEFAULT',
    NOW(), NOW()
) ON CONFLICT DO NOTHING;

-- 3. ลูกค้าร้อนใจ (Impatient customer)
INSERT INTO "ChaosEventDefinitions" ("PK", "Code", "Status", "EventKey", "DisplayName", "TriggerConfig", "ResponseWindowSeconds", "AllowedActions", "FailureEffects", "ActiveEffects", "RulesetKey", "CreatedDate", "UpdatedDate")
VALUES (
    gen_random_uuid(), 'CHAOS_IMPATIENT_CUSTOMER', 'PUBLISHED',
    'IMPATIENT_CUSTOMER',
    'ลูกค้าร้อนใจ ต้องรีบเสิร์ฟ',
    '{"type":"probability","chance":0.2}'::jsonb,
    8.000,
    '["serve_fast","give_discount"]'::jsonb,
    '{"coins":-30,"reputation":-3}'::jsonb,
    '{"coin_multiplier":2,"sabotageCardKey":"rush_hour"}'::jsonb,
    'DEFAULT',
    NOW(), NOW()
) ON CONFLICT DO NOTHING;

-- 4. วัตถุดิบหมด (Ingredient shortage)
INSERT INTO "ChaosEventDefinitions" ("PK", "Code", "Status", "EventKey", "DisplayName", "TriggerConfig", "ResponseWindowSeconds", "AllowedActions", "FailureEffects", "ActiveEffects", "RulesetKey", "CreatedDate", "UpdatedDate")
VALUES (
    gen_random_uuid(), 'CHAOS_INGREDIENT_SHORTAGE', 'PUBLISHED',
    'INGREDIENT_SHORTAGE',
    'วัตถุดิบหมด! ต้องไปตลาด',
    '{"type":"time","after_seconds":45}'::jsonb,
    20.000,
    '["go_market","use_substitute"]'::jsonb,
    '{"coins":-40,"reputation":-5}'::jsonb,
    '{"serve_speed":0.5,"sabotageCardKey":"delivery_delay"}'::jsonb,
    'DEFAULT',
    NOW(), NOW()
) ON CONFLICT DO NOTHING;

-- 5. ไฟดับ (Power outage)
INSERT INTO "ChaosEventDefinitions" ("PK", "Code", "Status", "EventKey", "DisplayName", "TriggerConfig", "ResponseWindowSeconds", "AllowedActions", "FailureEffects", "ActiveEffects", "RulesetKey", "CreatedDate", "UpdatedDate")
VALUES (
    gen_random_uuid(), 'CHAOS_POWER_OUTAGE', 'PUBLISHED',
    'POWER_OUTAGE',
    'ไฟดับ! ต้องใช้เครื่องปั่นสำรอง',
    '{"type":"customer_count","interval":12,"chance":0.15}'::jsonb,
    12.000,
    '["use_generator","wait"]'::jsonb,
    '{"coins":-60,"energy":-2}'::jsonb,
    '{"customer_patience":0.5,"sabotageCardKey":"power_flicker"}'::jsonb,
    'DEFAULT',
    NOW(), NOW()
) ON CONFLICT DO NOTHING;

-- 6. ตรวจสอบสุขอนามัย (Health inspection)
INSERT INTO "ChaosEventDefinitions" ("PK", "Code", "Status", "EventKey", "DisplayName", "TriggerConfig", "ResponseWindowSeconds", "AllowedActions", "FailureEffects", "ActiveEffects", "RulesetKey", "CreatedDate", "UpdatedDate")
VALUES (
    gen_random_uuid(), 'CHAOS_HEALTH_INSPECTION', 'PUBLISHED',
    'HEALTH_INSPECTION',
    'เจ้าหน้าที่ตรวจสุขอนามัย',
    '{"type":"time","after_seconds":60}'::jsonb,
    15.000,
    '["show_license","clean_fast"]'::jsonb,
    '{"coins":-80,"reputation":-10}'::jsonb,
    '{"coin_multiplier":1.5,"sabotageCardKey":"health_inspection"}'::jsonb,
    'DEFAULT',
    NOW(), NOW()
) ON CONFLICT DO NOTHING;

-- 7. ลูกค้า VIP (VIP customer arrives)
INSERT INTO "ChaosEventDefinitions" ("PK", "Code", "Status", "EventKey", "DisplayName", "TriggerConfig", "ResponseWindowSeconds", "AllowedActions", "FailureEffects", "ActiveEffects", "RulesetKey", "CreatedDate", "UpdatedDate")
VALUES (
    gen_random_uuid(), 'CHAOS_VIP_CUSTOMER', 'PUBLISHED',
    'VIP_CUSTOMER',
    'ลูกค้า VIP มาใช้บริการ',
    '{"type":"probability","chance":0.1}'::jsonb,
    10.000,
    '["serve_vip","give_free"]'::jsonb,
    '{"coins":-50,"reputation":-8}'::jsonb,
    '{"bonus_coins":200,"coin_multiplier":2}'::jsonb,
    'DEFAULT',
    NOW(), NOW()
) ON CONFLICT DO NOTHING;

-- 8. ฝนตกหนัก (Heavy rain)
INSERT INTO "ChaosEventDefinitions" ("PK", "Code", "Status", "EventKey", "DisplayName", "TriggerConfig", "ResponseWindowSeconds", "AllowedActions", "FailureEffects", "ActiveEffects", "RulesetKey", "CreatedDate", "UpdatedDate")
VALUES (
    gen_random_uuid(), 'CHAOS_HEAVY_RAIN', 'PUBLISHED',
    'HEAVY_RAIN',
    'ฝนตกหนัก ลูกค้าลดลง',
    '{"type":"time","after_seconds":90}'::jsonb,
    10.000,
    '["offer_delivery","close_early"]'::jsonb,
    '{"coins":-30,"reputation":-2}'::jsonb,
    '{"customer_spawn_rate":0.5,"sabotageCardKey":"sudden_rain"}'::jsonb,
    'DEFAULT',
    NOW(), NOW()
) ON CONFLICT DO NOTHING;

-- Verify
SELECT "EventKey", "DisplayName", "Status" FROM "ChaosEventDefinitions" ORDER BY "EventKey";