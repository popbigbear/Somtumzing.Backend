-- Seed data for Upgrades master table
-- Run this on production database AFTER the Upgrades table is created
-- Similar structure to the existing Upgrades table in scriptdb081226.txt

-- ============================================
-- Upgrades - ระบบอัปเกรดร้านค้า
-- Category: MORTAR (ครก), STOVE (เตา), TABLE (โต๊ะ), INGREDIENT (วัตถุดิบ), SPECIAL (พิเศษ)
-- CurrencyCode: COINS, DIAMONDS
-- Price: ราคาพื้นฐาน (Base Price) - ค่าใช้จ่ายต่อ Level = Price * (CurrentLevel + 1)
-- ============================================

INSERT INTO public."Upgrades" (
    "Code", "CreatedBy", "UpdatedBy", "Status",
    "UpgradeKey", "DisplayName", "Category", "CurrencyCode", "Price",
    "MaxLevel", "EffectConfig", "Description", "ImageUrl"
) VALUES
-- MORTAR (ครก) - เพิ่มความเร็วในการตำ
('UPG_001', NULL, NULL, 'PUBLISHED', 'mortar_level_1', 'ครกไม้พื้นฐาน', 'MORTAR', 'COINS', 100, 5, '{"poundSpeedBonus": 0.1}', 'เพิ่มความเร็วในการตำ 10%', '/assets/images/upgrades/mortar_wood.png'),
('UPG_002', NULL, NULL, 'PUBLISHED', 'mortar_level_2', 'ครกหินอ่อน', 'MORTAR', 'COINS', 250, 5, '{"poundSpeedBonus": 0.25}', 'เพิ่มความเร็วในการตำ 25%', '/assets/images/upgrades/mortar_stone.png'),
('UPG_003', NULL, NULL, 'PUBLISHED', 'mortar_level_3', 'ครกหินอ่อนพรีเมียม', 'MORTAR', 'COINS', 500, 5, '{"poundSpeedBonus": 0.45}', 'เพิ่มความเร็วในการตำ 45%', '/assets/images/upgrades/mortar_premium.png'),
('UPG_004', NULL, NULL, 'PUBLISHED', 'mortar_level_4', 'ครกทองคำ', 'MORTAR', 'DIAMONDS', 100, 5, '{"poundSpeedBonus": 0.7}', 'เพิ่มความเร็วในการตำ 70%', '/assets/images/upgrades/mortar_gold.png'),
('UPG_005', NULL, NULL, 'PUBLISHED', 'mortar_level_5', 'ครกอลิมพิก', 'MORTAR', 'DIAMONDS', 500, 5, '{"poundSpeedBonus": 1.0}', 'เพิ่มความเร็วในการตำ 100%', '/assets/images/upgrades/mortar_olympic.png'),

-- STOVE (เตา) - เพิ่มความเร็วการทำอาหาร/ลดเวลา
('UPG_006', NULL, NULL, 'PUBLISHED', 'stove_level_1', 'เตาถ่านพื้นฐาน', 'STOVE', 'COINS', 150, 5, '{"cookTimeReduction": 0.05}', 'ลดเวลาทำอาหาร 5%', '/assets/images/upgrades/stove_charcoal.png'),
('UPG_007', NULL, NULL, 'PUBLISHED', 'stove_level_2', 'เตาก๊าซธรรมดา', 'STOVE', 'COINS', 300, 5, '{"cookTimeReduction": 0.15}', 'ลดเวลาทำอาหาร 15%', '/assets/images/upgrades/stove_gas.png'),
('UPG_008', NULL, NULL, 'PUBLISHED', 'stove_level_3', 'เตาก๊าซอุตสาหกรรม', 'STOVE', 'COINS', 600, 5, '{"cookTimeReduction": 0.3}', 'ลดเวลาทำอาหาร 30%', '/assets/images/upgrades/stove_industrial.png'),
('UPG_009', NULL, NULL, 'PUBLISHED', 'stove_level_4', 'เตาไฟฟ้าอัจฉริยะ', 'STOVE', 'DIAMONDS', 150, 5, '{"cookTimeReduction": 0.5}', 'ลดเวลาทำอาหาร 50%', '/assets/images/upgrades/stove_smart.png'),
('UPG_010', NULL, NULL, 'PUBLISHED', 'stove_level_5', 'เตานิวเคลียร์', 'STOVE', 'DIAMONDS', 800, 5, '{"cookTimeReduction": 0.75}', 'ลดเวลาทำอาหาร 75%', '/assets/images/upgrades/stove_nuclear.png'),

-- TABLE (โต๊ะ) - เพิ่มจำนวนโต๊ะ/ลูกค้า
('UPG_011', NULL, NULL, 'PUBLISHED', 'table_level_1', 'โต๊ะไม้เดี่ยว', 'TABLE', 'COINS', 200, 3, '{"extraTables": 1}', 'เพิ่มโต๊ะได้ 1 โต๊ะ', '/assets/images/upgrades/table_wood.png'),
('UPG_012', NULL, NULL, 'PUBLISHED', 'table_level_2', 'โต๊ะชุดใหญ่', 'TABLE', 'COINS', 400, 3, '{"extraTables": 2}', 'เพิ่มโต๊ะได้ 2 โต๊ะ', '/assets/images/upgrades/table_set.png'),
('UPG_013', NULL, NULL, 'PUBLISHED', 'table_level_3', 'โต๊ะ VIP', 'TABLE', 'DIAMONDS', 200, 3, '{"extraTables": 3, "vipChance": 0.1}', 'เพิ่มโต๊ะ 3 โต๊ะ + โอกาสลูกค้า VIP 10%', '/assets/images/upgrades/table_vip.png'),

-- INGREDIENT (วัตถุดิบ) - เพิ่มปริมาณวัตถุดิบสูงสุด
('UPG_014', NULL, NULL, 'PUBLISHED', 'ingredient_storage_1', 'ตู้เย็นเล็ก', 'INGREDIENT', 'COINS', 300, 5, '{"maxQuantityBonus": 10}', 'เพิ่มปริมาณวัตถุดิบสูงสุด +10', '/assets/images/upgrades/fridge_small.png'),
('UPG_015', NULL, NULL, 'PUBLISHED', 'ingredient_storage_2', 'ตู้เย็นกลาง', 'INGREDIENT', 'COINS', 600, 5, '{"maxQuantityBonus": 25}', 'เพิ่มปริมาณวัตถุดิบสูงสุด +25', '/assets/images/upgrades/fridge_medium.png'),
('UPG_016', NULL, NULL, 'PUBLISHED', 'ingredient_storage_3', 'ตู้เย็นใหญ่', 'INGREDIENT', 'COINS', 1000, 5, '{"maxQuantityBonus": 50}', 'เพิ่มปริมาณวัตถุดิบสูงสุด +50', '/assets/images/upgrades/fridge_large.png'),
('UPG_017', NULL, NULL, 'PUBLISHED', 'ingredient_storage_4', 'คลังสินค้าหนาว', 'INGREDIENT', 'DIAMONDS', 300, 5, '{"maxQuantityBonus": 100}', 'เพิ่มปริมาณวัตถุดิบสูงสุด +100', '/assets/images/upgrades/warehouse_cold.png'),
('UPG_018', NULL, NULL, 'PUBLISHED', 'ingredient_quality_1', 'วัตถุดิบคุณภาพดี', 'INGREDIENT', 'DIAMONDS', 500, 3, '{"qualityBonus": 0.1}', 'เพิ่มคุณภาพวัตถุดิบ 10% (ราคาขายสูงขึ้น)', '/assets/images/upgrades/quality_basic.png'),

-- SPECIAL (พิเศษ) - ความสามารถพิเศษ
('UPG_019', NULL, NULL, 'PUBLISHED', 'special_lucky_charm', 'ของขวัญโชคดี', 'SPECIAL', 'DIAMONDS', 1000, 1, '{"luckyChance": 0.05}', 'โอกาสได้เหรียญเพิ่ม 5% ต่อการขาย', '/assets/images/upgrades/lucky_charm.png'),
('UPG_020', NULL, NULL, 'PUBLISHED', 'special_speed_boost', 'ยาเพิ่มความเร็ว', 'SPECIAL', 'DIAMONDS', 800, 3, '{"speedBoostDuration": 10}', 'ได้ Speed Boost ใช้งานได้ 10 วินาทีต่อรัน', '/assets/images/upgrades/speed_boost.png'),
('UPG_021', NULL, NULL, 'PUBLISHED', 'special_auto_serve', 'ระบบเสิร์ฟอัตโนมัติ', 'SPECIAL', 'DIAMONDS', 2000, 1, '{"autoServeChance": 0.2}', 'โอกาสเสิร์ฟอัตโนมัติ 20% (ไม่ต้องตำ)', '/assets/images/upgrades/auto_serve.png'),
('UPG_022', NULL, NULL, 'PUBLISHED', 'special_double_coin', 'เหรียญคู่', 'SPECIAL', 'DIAMONDS', 3000, 1, '{"doubleCoinChance": 0.1}', 'โอกาสได้เหรียญคู่ 10% ต่อการขาย', '/assets/images/upgrades/double_coin.png')

ON CONFLICT ("UpgradeKey") DO UPDATE SET
    "DisplayName" = EXCLUDED."DisplayName",
    "Category" = EXCLUDED."Category",
    "CurrencyCode" = EXCLUDED."CurrencyCode",
    "Price" = EXCLUDED."Price",
    "MaxLevel" = EXCLUDED."MaxLevel",
    "EffectConfig" = EXCLUDED."EffectConfig",
    "Description" = EXCLUDED."Description",
    "ImageUrl" = EXCLUDED."ImageUrl",
    "UpdatedDate" = CURRENT_TIMESTAMP,
    "Status" = EXCLUDED."Status";