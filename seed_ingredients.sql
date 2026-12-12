-- Seed data for Ingredients master table
-- Run this on production database AFTER create_ingredients_table.sql

-- ============================================
-- Ingredients - วัตถุดิบหลักสำหรับทำส้มตำ
-- ============================================

INSERT INTO "Ingredients" ("PK", "Code", "Status", "ItemKey", "DisplayName", "Description", "ImageUrl", "PricePerUnit", "BaseMaxQuantity", "MaxQuantityPerLevel", "SortOrder", "Category", "CreatedDate", "UpdatedDate")
VALUES
-- Basic ingredients (ทุกคนต้องมี)
(gen_random_uuid(), 'ING_001', 'ACTIVE', 'chili', 'พริกขี้หนู', 'พริกเผาให้ความเผ็ด น้ำตาลให้ความหวาน', '/assets/images/ingredients/chili.png', 5, 50, 10, 1, 'basic', NOW(), NOW()),
(gen_random_uuid(), 'ING_002', 'ACTIVE', 'lime', 'มะนาว', 'น้ำมะนาวให้ความเปรี้ยวสดชื่น', '/assets/images/ingredients/lime.png', 5, 50, 10, 2, 'basic', NOW(), NOW()),
(gen_random_uuid(), 'ING_003', 'ACTIVE', 'fish', 'น้ำปลา', 'น้ำปลาคุณภาพดี ให้ความเค็มอร่อย', '/assets/images/ingredients/fish.png', 10, 30, 8, 3, 'basic', NOW(), NOW()),
(gen_random_uuid(), 'ING_004', 'ACTIVE', 'sugar', 'น้ำตาลปี๊บ', 'น้ำตาลปี๊บให้ความหวานมัน', '/assets/images/ingredients/sugar.png', 5, 50, 10, 4, 'basic', NOW(), NOW()),
(gen_random_uuid(), 'ING_005', 'ACTIVE', 'fermented', 'ก้อนข้าวหมัก', 'ข้าวหมักให้กลิ่นหอมและความมัน', '/assets/images/ingredients/fermented.png', 8, 40, 8, 5, 'basic', NOW(), NOW()),

-- Premium ingredients (ปลดล็อกระดับสูง)
(gen_random_uuid(), 'ING_006', 'ACTIVE', 'tomato', 'มะเขือเทศ', 'มะเขือเทศสุก ให้ความเปรี้ยวหวาน', '/assets/images/ingredients/tomato.png', 12, 20, 5, 6, 'premium', NOW(), NOW()),
(gen_random_uuid(), 'ING_007', 'ACTIVE', 'longbean', 'ถั่วฝักยาว', 'ถั่วฝักยาวอ่อน ให้ความแคระ', '/assets/images/ingredients/longbean.png', 15, 15, 5, 7, 'premium', NOW(), NOW()),
(gen_random_uuid(), 'ING_008', 'ACTIVE', 'peanut', 'ถั่วลิสง', 'ถั่วลิสงคั่ว ให้ความหอมมัน', '/assets/images/ingredients/peanut.png', 10, 25, 5, 8, 'premium', NOW(), NOW()),
(gen_random_uuid(), 'ING_009', 'ACTIVE', 'dried_shrimp', 'กุ้งแห้ง', 'กุ้งแห้งคุณภาพ ให้รสชาติหอม濃郁', '/assets/images/ingredients/dried_shrimp.png', 20, 20, 5, 9, 'premium', NOW(), NOW()),
(gen_random_uuid(), 'ING_010', 'ACTIVE', 'palm_sugar', 'น้ำตาลมะพร้าว', 'น้ำตาลมะพร้าวออร์แกนิก ให้ความหวานกรอบ', '/assets/images/ingredients/palm_sugar.png', 15, 15, 5, 10, 'premium', NOW(), NOW()),

-- Special ingredients (หายาก/อีเวนต์)
(gen_random_uuid(), 'ING_011', 'ACTIVE', 'bird_chili', 'พริกชี้ฟ้า', 'พริกชี้ฟ้าพันธุ์หายาก เผ็ดสุดๆ', '/assets/images/ingredients/bird_chili.png', 50, 10, 2, 11, 'special', NOW(), NOW()),
(gen_random_uuid(), 'ING_012', 'ACTIVE', 'krabi_lime', 'มะนาวกระบี่', 'มะนาวพันธุ์กระบี่ เปรี้ยวหอมพิเศษ', '/assets/images/ingredients/krabi_lime.png', 40, 10, 2, 12, 'special', NOW(), NOW()),
(gen_random_uuid(), 'ING_013', 'ACTIVE', 'golden_fish', 'น้ำปลาทองคำ', 'น้ำปลาพรีเมียม รสชาติเข้มข้น', '/assets/images/ingredients/golden_fish.png', 100, 5, 1, 13, 'special', NOW(), NOW()),

-- Run ingredients (คีย์ตรงกับ engine ฝั่ง frontend: mango, saltedCrab, freshShrimp, msg, garlic)
(gen_random_uuid(), 'ING_014', 'ACTIVE', 'mango', 'มะม่วง', 'มะม่วงเปรี้ยวเพิ่มรสจัดจ้าน', '/assets/images/ingredients/mango.png', 8, 30, 8, 14, 'basic', NOW(), NOW()),
(gen_random_uuid(), 'ING_015', 'ACTIVE', 'saltedCrab', 'ปูดอง', 'ปูดองเค็มมันเพิ่มความนัว', '/assets/images/ingredients/saltedCrab.png', 25, 15, 5, 15, 'premium', NOW(), NOW()),
(gen_random_uuid(), 'ING_016', 'ACTIVE', 'freshShrimp', 'กุ้งสด', 'กุ้งสดเนื้อเด้ง', '/assets/images/ingredients/freshShrimp.png', 20, 15, 5, 16, 'premium', NOW(), NOW()),
(gen_random_uuid(), 'ING_017', 'ACTIVE', 'msg', 'ผงชูรส', 'ผงชูรสเพิ่มความนัวกลมกล่อม', '/assets/images/ingredients/msg.png', 5, 50, 10, 17, 'basic', NOW(), NOW()),
(gen_random_uuid(), 'ING_018', 'ACTIVE', 'garlic', 'กระเทียม', 'กระเทียมสดเพิ่มความหอม', '/assets/images/ingredients/garlic.png', 5, 30, 8, 18, 'basic', NOW(), NOW())

ON CONFLICT ("ItemKey") DO UPDATE SET
    "DisplayName" = EXCLUDED."DisplayName",
    "Description" = EXCLUDED."Description",
    "ImageUrl" = EXCLUDED."ImageUrl",
    "PricePerUnit" = EXCLUDED."PricePerUnit",
    "BaseMaxQuantity" = EXCLUDED."BaseMaxQuantity",
    "MaxQuantityPerLevel" = EXCLUDED."MaxQuantityPerLevel",
    "SortOrder" = EXCLUDED."SortOrder",
    "Category" = EXCLUDED."Category",
    "UpdatedDate" = NOW(),
    "Status" = EXCLUDED."Status";