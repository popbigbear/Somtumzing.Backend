-- ============================================================
-- Seed: Attributes master 12 ค่า (รถเข็น 6 + ตัวละคร 6)
-- รันหลัง create_player_attributes.sql (idempotent — รันซ้ำอัปเดตค่าทับ)
-- PERCENT: BaseValue 100 = ปกติ, การ์ด +25% คือคูณ 1.25
-- FLAT (tip_chance): BaseValue เป็นแต้มเปอร์เซ็นต์โดยตรง (เริ่ม 5%)
-- ============================================================

INSERT INTO public."Attributes" ("PK", "Code", "Status", "AttributeKey", "DisplayName", "Description", "ImageUrl", "AttributeGroup", "ValueType", "BaseValue", "GrowthPerLevel", "MaxLevel", "MinValue", "MaxValue", "LevelUpCost", "SortOrder", "CreatedDate", "UpdatedDate")
VALUES
-- ============ รถเข็น (CART) ============
(gen_random_uuid(), 'ATTR_001', 'ACTIVE', 'cart_speed', 'ความเร็วรถเข็น', 'เข็นเร็วขึ้น หลบเทศกิจและเจ้าหน้าที่พ้นง่าย ย้ายที่ได้รวดเร็ว', '/assets/images/attributes/cart_speed.png', 'CART', 'PERCENT', 100, 2, 20, 10, 250, 150, 1, NOW(), NOW()),
(gen_random_uuid(), 'ATTR_002', 'ACTIVE', 'customer_attraction', 'ดึงดูดลูกค้า', 'ลูกค้าเข้าร้านถี่ขึ้น ลดเวลารอคิวและออเดอร์แรก', '/assets/images/attributes/customer_attraction.png', 'CART', 'PERCENT', 100, 2, 20, 10, 250, 150, 2, NOW(), NOW()),
(gen_random_uuid(), 'ATTR_003', 'ACTIVE', 'queue_endurance', 'ความทนคิว', 'ลูกค้ารอได้นานขึ้นก่อนจะหงุดหงิดหรือเดินหนี', '/assets/images/attributes/queue_endurance.png', 'CART', 'PERCENT', 100, 2, 20, 10, 250, 150, 3, NOW(), NOW()),
(gen_random_uuid(), 'ATTR_004', 'ACTIVE', 'inspection_evasion', 'หลบการตรวจ', 'ลดความถี่และระยะเวลาเจ้าหน้าที่มาตรวจร้าน', '/assets/images/attributes/inspection_evasion.png', 'CART', 'PERCENT', 100, 1, 20, 0, 250, 200, 4, NOW(), NOW()),
(gen_random_uuid(), 'ATTR_005', 'ACTIVE', 'cart_capacity', 'ความจุรถเข็น', 'บรรทุกวัตถุดิบได้มากขึ้น เก็บของสำรองได้เยอะขึ้น', '/assets/images/attributes/cart_capacity.png', 'CART', 'PERCENT', 100, 3, 20, 10, 300, 150, 5, NOW(), NOW()),
(gen_random_uuid(), 'ATTR_006', 'ACTIVE', 'road_presence', 'ความโดดเด่นหน้าร้าน', 'หน้าร้านสะดุดตา เพิ่มโอกาสลูกค้า VIP และทิปหนัก', '/assets/images/attributes/road_presence.png', 'CART', 'PERCENT', 100, 2, 20, 10, 250, 200, 6, NOW(), NOW()),

-- ============ ตัวละคร (PLAYER) ============
(gen_random_uuid(), 'ATTR_007', 'ACTIVE', 'cooking_speed', 'ความเร็วทำอาหาร', 'ปรุงส้มตำทุกขั้นตอนเสร็จเร็วขึ้น', '/assets/images/attributes/cooking_speed.png', 'PLAYER', 'PERCENT', 100, 2, 20, 10, 250, 150, 7, NOW(), NOW()),
(gen_random_uuid(), 'ATTR_008', 'ACTIVE', 'pounding_speed', 'ความเร็วตำ', 'ลดเวลารอการตำส้มตำต่อจาน ทำให้เสิร์ฟไวขึ้น', '/assets/images/attributes/pounding_speed.png', 'PLAYER', 'PERCENT', 100, 3, 20, 10, 250, 150, 8, NOW(), NOW()),
(gen_random_uuid(), 'ATTR_009', 'ACTIVE', 'taste_quality', 'ความอร่อย', 'ฝีมือทำอาหารอร่อยขึ้น รีวิวดีขึ้น คะแนนความอร่อยสูง', '/assets/images/attributes/taste_quality.png', 'PLAYER', 'PERCENT', 100, 2, 20, 10, 250, 200, 9, NOW(), NOW()),
(gen_random_uuid(), 'ATTR_010', 'ACTIVE', 'tip_chance', 'โอกาสได้ทิป', 'เปอร์เซ็นต์โอกาสที่ลูกค้าจะให้ทิปเพิ่มต่อออเดอร์', '/assets/images/attributes/tip_chance.png', 'PLAYER', 'FLAT', 5, 0.5, 30, 0, 50, 300, 10, NOW(), NOW()),
(gen_random_uuid(), 'ATTR_011', 'ACTIVE', 'charm', 'เสน่ห์วาทศิลป์', 'พูดจาดีลูกค้าใจเย็นลง ลดคอมเพลน โอกาสรีวิวบวกมากขึ้น', '/assets/images/attributes/charm.png', 'PLAYER', 'PERCENT', 100, 2, 20, 10, 250, 150, 11, NOW(), NOW()),
(gen_random_uuid(), 'ATTR_012', 'ACTIVE', 'stamina', 'ความอึด', 'เหนื่อยช้าลง ฟื้นพลังงานระหว่างวันได้เร็วขึ้น', '/assets/images/attributes/stamina.png', 'PLAYER', 'PERCENT', 100, 2, 20, 10, 250, 150, 12, NOW(), NOW())

ON CONFLICT ("AttributeKey") DO UPDATE SET
    "DisplayName" = EXCLUDED."DisplayName",
    "Description" = EXCLUDED."Description",
    "ImageUrl" = EXCLUDED."ImageUrl",
    "AttributeGroup" = EXCLUDED."AttributeGroup",
    "ValueType" = EXCLUDED."ValueType",
    "BaseValue" = EXCLUDED."BaseValue",
    "GrowthPerLevel" = EXCLUDED."GrowthPerLevel",
    "MaxLevel" = EXCLUDED."MaxLevel",
    "MinValue" = EXCLUDED."MinValue",
    "MaxValue" = EXCLUDED."MaxValue",
    "LevelUpCost" = EXCLUDED."LevelUpCost",
    "SortOrder" = EXCLUDED."SortOrder",
    "Status" = 'ACTIVE',
    "UpdatedDate" = NOW();

-- Verify: ต้องได้ 12 แถว (CART 6 / PLAYER 6)
SELECT "AttributeGroup", COUNT(*) AS attribute_count
FROM public."Attributes"
WHERE "Status" = 'ACTIVE'
GROUP BY "AttributeGroup"
ORDER BY "AttributeGroup";
