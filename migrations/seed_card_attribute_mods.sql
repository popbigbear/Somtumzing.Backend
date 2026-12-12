-- ============================================================
-- Seed: การ์ด support ใหม่ (บวก attribute กลางรัน) + SabotageCardAttributeMods
-- รันหลัง create_player_attributes.sql และ seed_attributes.sql (และ seed_sabotage_cards.sql ถ้ายังไม่รัน)
-- idempotent — รันซ้ำได้ การ์ดเดิม/ค่าลบเดิมถูกอัปเดตทับตามไฟล์นี้
-- หมายเหตุ JOIN ทุกตัวต้องมีเงื่อนไขเชื่อมชัดเจน (บทเรียนจาก create_menu_recipes.sql)
-- ============================================================

-- 1) การ์ดบวกใหม่ Kind = 'support' (ผลอยู่ตาม EffectDurationSeconds ของการ์ด)
INSERT INTO public."SabotageCards" ("PK", "Code", "Status", "CardKey", "DisplayName", "Kind", "Tier", "EnergyCostPct", "EffectDurationSeconds", "CounterActionCode", "EffectConfig", "RulesetKey", "ImageUrl", "CreatedDate", "UpdatedDate")
VALUES
(gen_random_uuid(), 'SAB_B001', 'PUBLISHED', 'turbo_cart', 'เทอร์โบติดล้อรถเข็น', 'support', 1, 0.10, 30, '',
 '{"description":"ติดเทอร์โบให้รถเข็น เข็นเร็วขึ้น หลบเจ้าหน้าที่พ้นง่าย","attributeMods":[{"attributeKey":"cart_speed","modType":"PERCENT","value":25}]}'::jsonb,
 'DEFAULT', '/assets/images/modifiers/turbo_cart.png', NOW(), NOW()),
(gen_random_uuid(), 'SAB_B002', 'PUBLISHED', 'golden_sign', 'ป้ายทองหน้าร้าน', 'support', 1, 0.15, 30, '',
 '{"description":"ป้ายทองเด่นสะดุดตา ลูกค้าเข้าร้านมากขึ้น","attributeMods":[{"attributeKey":"customer_attraction","modType":"PERCENT","value":20},{"attributeKey":"road_presence","modType":"PERCENT","value":10}]}'::jsonb,
 'DEFAULT', '/assets/images/modifiers/golden_sign.png', NOW(), NOW()),
(gen_random_uuid(), 'SAB_B003', 'PUBLISHED', 'standing_fan', 'พัดลมยักษ์หน้าร้าน', 'support', 1, 0.10, 30, '',
 '{"description":"พัดลมใหญ่เป่าเย็น ลูกค้ารอคิวได้นานขึ้นอย่างสบาย","attributeMods":[{"attributeKey":"queue_endurance","modType":"PERCENT","value":20}]}'::jsonb,
 'DEFAULT', '/assets/images/modifiers/standing_fan.png', NOW(), NOW()),
(gen_random_uuid(), 'SAB_B004', 'PUBLISHED', 'sharp_knife', 'มีดและครกคมกริบ', 'support', 1, 0.15, 30, '',
 '{"description":"อุปกรณ์คมกริบ ตำแหลกไวกว่าเดิมเยอะ","attributeMods":[{"attributeKey":"pounding_speed","modType":"PERCENT","value":25}]}'::jsonb,
 'DEFAULT', '/assets/images/modifiers/sharp_knife.png', NOW(), NOW()),
(gen_random_uuid(), 'SAB_B005', 'PUBLISHED', 'secret_recipe', 'สูตรลับประจำร้าน', 'support', 2, 0.25, 45, '',
 '{"description":"สูตรลับถ่ายทอดรุ่นสู่รุ่น อร่อยขึ้นจนลูกค้าให้ทิป","attributeMods":[{"attributeKey":"taste_quality","modType":"PERCENT","value":20},{"attributeKey":"tip_chance","modType":"FLAT","value":3}]}'::jsonb,
 'DEFAULT', '/assets/images/modifiers/secret_recipe.png', NOW(), NOW()),
(gen_random_uuid(), 'SAB_B006', 'PUBLISHED', 'sweet_talk', 'คารมแม่ค้า', 'support', 1, 0.10, 30, '',
 '{"description":"วาทศิลป์ชั้นเลิศ ลูกค้าประทับใจและใจเย็นลง","attributeMods":[{"attributeKey":"charm","modType":"PERCENT","value":25}]}'::jsonb,
 'DEFAULT', '/assets/images/modifiers/sweet_talk.png', NOW(), NOW()),
(gen_random_uuid(), 'SAB_B007', 'PUBLISHED', 'energy_drink', 'เครื่องดื่มชูกำลัง', 'support', 1, 0.15, 30, '',
 '{"description":"ชูกำลังหนึ่งกระป๋อง ปราดเปรียวอึดขึ้นทันที","attributeMods":[{"attributeKey":"stamina","modType":"PERCENT","value":20},{"attributeKey":"cooking_speed","modType":"PERCENT","value":10}]}'::jsonb,
 'DEFAULT', '/assets/images/modifiers/energy_drink.png', NOW(), NOW())
ON CONFLICT ("RulesetKey", "CardKey") DO NOTHING;

-- 2) Mapping การ์ด -> attribute mods (บวกของ support + ลบของ sabotage เดิม)
INSERT INTO public."SabotageCardAttributeMods" ("PK", "Code", "Status", "SabotageCardPK", "AttributePK", "AttributeKey", "ModType", "Value", "CreatedDate", "UpdatedDate")
SELECT
    gen_random_uuid(),
    LEFT('MOD_' || m."CardKey" || '_' || m."AttributeKey" || '_' || m."ModType", 40),
    'ACTIVE',
    c."PK",
    a."PK",
    m."AttributeKey",
    m."ModType",
    m."Value",
    NOW(),
    NOW()
FROM (
    VALUES
        -- ===== การ์ด support (บวก) =====
        ('turbo_cart',     'DEFAULT', 'cart_speed',          'PERCENT',  25),
        ('golden_sign',    'DEFAULT', 'customer_attraction', 'PERCENT',  20),
        ('golden_sign',    'DEFAULT', 'road_presence',       'PERCENT',  10),
        ('standing_fan',   'DEFAULT', 'queue_endurance',     'PERCENT',  20),
        ('sharp_knife',    'DEFAULT', 'pounding_speed',      'PERCENT',  25),
        ('secret_recipe',  'DEFAULT', 'taste_quality',       'PERCENT',  20),
        ('secret_recipe',  'DEFAULT', 'tip_chance',          'FLAT',      3),
        ('sweet_talk',     'DEFAULT', 'charm',               'PERCENT',  25),
        ('energy_drink',   'DEFAULT', 'stamina',             'PERCENT',  20),
        ('energy_drink',   'DEFAULT', 'cooking_speed',       'PERCENT',  10),

        -- ===== การ์ด sabotage เดิม (ลบ) =====
        ('fly_swarm',           'DEFAULT', 'customer_attraction', 'PERCENT', -30),
        ('fly_swarm',           'DEFAULT', 'queue_endurance',     'PERCENT', -20),
        ('sudden_rain',         'DEFAULT', 'customer_attraction', 'PERCENT', -50),
        ('sudden_rain',         'DEFAULT', 'road_presence',       'PERCENT', -20),
        ('power_flicker',       'DEFAULT', 'cooking_speed',       'PERCENT', -10),
        ('power_flicker',       'DEFAULT', 'taste_quality',       'PERCENT', -15),
        ('ingredient_spoil',    'DEFAULT', 'taste_quality',       'PERCENT', -20),
        ('rush_hour',           'DEFAULT', 'queue_endurance',     'PERCENT', -30),
        ('health_inspection',   'DEFAULT', 'inspection_evasion',  'PERCENT', -40),
        ('competitor_sabotage', 'DEFAULT', 'cart_speed',          'PERCENT', -20),
        ('competitor_sabotage', 'DEFAULT', 'road_presence',       'PERCENT', -15),
        ('equipment_jam',       'DEFAULT', 'cooking_speed',       'PERCENT', -30),
        ('equipment_jam',       'DEFAULT', 'pounding_speed',      'PERCENT', -20),
        ('delivery_delay',      'DEFAULT', 'cart_capacity',       'PERCENT', -20),
        ('tessakit_move',       'DEFAULT', 'cart_speed',          'PERCENT', -30),
        ('tessakit_move',       'DEFAULT', 'inspection_evasion',  'PERCENT', -25),
        ('viral_bad_review',    'DEFAULT', 'taste_quality',       'PERCENT', -25),
        ('viral_bad_review',    'DEFAULT', 'customer_attraction', 'PERCENT', -20),
        ('supply_chain_cut',    'DEFAULT', 'cart_capacity',       'PERCENT', -30),
        ('vip_critic',          'DEFAULT', 'tip_chance',          'FLAT',      5)
) AS m("CardKey", "RulesetKey", "AttributeKey", "ModType", "Value")
JOIN public."SabotageCards" c
  ON c."CardKey" = m."CardKey"
 AND c."RulesetKey" = m."RulesetKey"
 AND c."Status" = 'PUBLISHED'
JOIN public."Attributes" a
  ON a."AttributeKey" = m."AttributeKey"
 AND a."Status" = 'ACTIVE'
ON CONFLICT ("SabotageCardPK", "AttributePK", "ModType") DO UPDATE SET
    "Value" = EXCLUDED."Value",
    "Status" = 'ACTIVE',
    "UpdatedDate" = NOW();

-- 3) Verify: ทุกการ์ดที่ map ต้องเห็น attribute mods ของตัวเอง
SELECT c."CardKey", c."DisplayName", m."AttributeKey", m."ModType", m."Value"
FROM public."SabotageCardAttributeMods" m
JOIN public."SabotageCards" c ON c."PK" = m."SabotageCardPK"
WHERE m."Status" = 'ACTIVE'
ORDER BY c."Kind", c."CardKey", m."AttributeKey";
