-- ============================================================
-- Menu Recipe Ingredients (เพิ่มเติม): วัตถุดิบครบถ้วน หลากหลาย สนุกสนาน
-- สำหรับเกมส้มตำซิ่ง — รองรับ Ingredients ทั้ง 18 รายการ
-- รันบน database จริง (idempotent — รันซ้ำได้ ไม่สร้างแถวซ้ำ)
-- ============================================================

INSERT INTO public."MenuRecipeIngredients" ("PK", "Code", "Status", "MenuRecipePK", "IngredientPK", "ItemKey", "Quantity", "CreatedDate", "UpdatedDate")
SELECT
    gen_random_uuid(),
    LEFT('RI_' || r."MenuKey" || '_' || line."ItemKey", 40),
    'ACTIVE',
    r."PK",
    i."PK",
    line."ItemKey",
    line."Quantity",
    NOW(),
    NOW()
FROM (
    VALUES
        -- somtam_thai (ส้มตำไทย) - คลาสสิกครบรส
        ('somtam_thai', 'chili', 3),
        ('somtam_thai', 'lime', 2),
        ('somtam_thai', 'fish', 2),
        ('somtam_thai', 'sugar', 2),
        ('somtam_thai', 'tomato', 1),
        ('somtam_thai', 'longbean', 1),
        ('somtam_thai', 'peanut', 1),
        ('somtam_thai', 'msg', 1),
        ('somtam_thai', 'garlic', 1),
        -- somtam_plara (ส้มตำปูปลาร้า) - รสเข้มข้น
        ('somtam_plara', 'chili', 3),
        ('somtam_plara', 'fermented', 3),
        ('somtam_plara', 'glodenFish', 2),
        ('somtam_plara', 'dried_shrimp', 1),
        ('somtam_plara', 'longbean', 2),
        ('somtam_plara', 'lime', 1),
        ('somtam_plara', 'fish', 1),
        ('somtam_plara', 'sugar', 1),
        ('somtam_plara', 'tomato', 1),
        ('somtam_plara', 'msg', 1),
        -- somtam_poo (ส้มตำปู) - ปูเน้นๆ
        ('somtam_poo', 'chili', 3),
        ('somtam_poo', 'saltedCrab', 3),
        ('somtam_poo', 'lime', 2),
        ('somtam_poo', 'fish', 1),
        ('somtam_poo', 'sugar', 1),
        ('somtam_poo', 'tomato', 1),
        ('somtam_poo', 'longbean', 1),
        ('somtam_poo', 'garlic', 1),
        -- somtam_mango (ส้มตำมะม่วง) - เปรี้ยวหวาน
        ('somtam_mango', 'mango', 3),
        ('somtam_mango', 'chili', 2),
        ('somtam_mango', 'lime', 1),
        ('somtam_mango', 'fish', 1),
        ('somtam_mango', 'sugar', 1),
        ('somtam_mango', 'tomato', 1),
        ('somtam_mango', 'garlic', 1),
        ('somtam_mango', 'msg', 1),
        -- somtam_shrimp (ส้มตำกุ้งสด) - กุ้งเด้ง
        ('somtam_shrimp', 'freshShrimp', 3),
        ('somtam_shrimp', 'chili', 2),
        ('somtam_shrimp', 'lime', 2),
        ('somtam_shrimp', 'fish', 2),
        ('somtam_shrimp', 'sugar', 1),
        ('somtam_shrimp', 'tomato', 1),
        ('somtam_shrimp', 'garlic', 1),
        -- somtam_corn (ส้มตำข้าวโพด) - หวานมัน
        ('somtam_corn', 'chili', 2),
        ('somtam_corn', 'coconutSugar', 2),
        ('somtam_corn', 'tomato', 2),
        ('somtam_corn', 'lime', 1),
        ('somtam_corn', 'fish', 1),
        ('somtam_corn', 'longbean', 1),
        ('somtam_corn', 'msg', 1),
        -- somtam_fruit (ส้มตำผลไม้) - ผลไม้รวม
        ('somtam_fruit', 'chili', 2),
        ('somtam_fruit', 'lime', 2),
        ('somtam_fruit', 'coconutSugar', 2),
        ('somtam_fruit', 'mango', 2),
        ('somtam_fruit', 'krabi_lime', 1),
        ('somtam_fruit', 'fish', 1),
        ('somtam_fruit', 'tomato', 1),
        -- somtam_spicy (ส้มตำเผ็ดพิเศษ) - เผ็ดสุดขั้ว
        ('somtam_spicy', 'bird_chili', 4),
        ('somtam_spicy', 'fermented', 2),
        ('somtam_spicy', 'lime', 1),
        ('somtam_spicy', 'fish', 1),
        ('somtam_spicy', 'sugar', 1),
        ('somtam_spicy', 'msg', 1),
        ('somtam_spicy', 'garlic', 1),
        ('somtam_spicy', 'longbean', 1),
        ('somtam_spicy', 'krabi_lime', 1)
) AS line("MenuKey", "ItemKey", "Quantity")
JOIN public."MenuRecipes" r ON r."MenuKey" = line."MenuKey" AND r."Status" = 'ACTIVE'
JOIN public."Ingredients" i ON i."ItemKey" = line."ItemKey" AND i."Status" = 'ACTIVE'
ON CONFLICT ("MenuRecipePK", "IngredientPK") DO UPDATE SET
    "ItemKey" = EXCLUDED."ItemKey",
    "Quantity" = EXCLUDED."Quantity",
    "Status" = 'ACTIVE',
    "UpdatedDate" = NOW();

-- Verify: แต่ละเมนูมีวัตถุดิบอะไรบ้าง รวมกี่ช้อน
SELECT r."MenuKey", r."DisplayName" AS menu_name, COUNT(l."PK") AS ingredient_count, SUM(l."Quantity") AS total_spoons
FROM public."MenuRecipes" r
LEFT JOIN public."MenuRecipeIngredients" l ON l."MenuRecipePK" = r."PK" AND l."Status" = 'ACTIVE'
WHERE r."Status" = 'ACTIVE'
GROUP BY r."PK", r."MenuKey", r."DisplayName", r."SortOrder"
ORDER BY r."SortOrder";

-- รายละเอียดวัตถุดิบต่อเมนู
SELECT r."DisplayName" AS menu, l."ItemKey", l."Quantity"
FROM public."MenuRecipeIngredients" l
JOIN public."MenuRecipes" r ON r."PK" = l."MenuRecipePK"
WHERE r."Status" = 'ACTIVE' AND l."Status" = 'ACTIVE'
ORDER BY r."SortOrder", l."Quantity" DESC;
