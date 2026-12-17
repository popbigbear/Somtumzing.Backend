-- ============================================================
-- Ingredients + Menu Recipes ใหม่: ยำ / ลาบ / น้ำตก / ต้มแซ่บ
-- สำหรับร้านส้มตำซิ่ง — รันบน database จริง (idempotent — รันซ้ำได้)
-- ============================================================

-- 1) Ingredients ใหม่ (ถ้ายังไม่มี ItemKey นี้จะแทรก, ถ้ามีอยู่แล้วจะข้าม)
INSERT INTO public."Ingredients" ("PK", "Code", "Status", "ItemKey", "DisplayName", "Description", "ImageUrl", "PricePerUnit", "BaseMaxQuantity", "MaxQuantityPerLevel", "SortOrder", "Category", "CreatedDate", "UpdatedDate")
VALUES
    (gen_random_uuid(), 'ING_019', 'ACTIVE', 'lemongrass', 'ตะไคร้', 'ตะไคร้ซอยให้ความหอมเผ็ดอ่อน ๆ', '/assets/images/ingredients/lemongrass.png', 6, 40, 8, 19, 'basic', NOW(), NOW()),
    (gen_random_uuid(), 'ING_020', 'ACTIVE', 'kaffir_lime_leaf', 'ใบมะกรูด', 'ใบมะกรูดฉีกให้กลิ่นหอมเอกลักษณ์', '/assets/images/ingredients/kaffir_lime_leaf.png', 5, 30, 6, 20, 'basic', NOW(), NOW()),
    (gen_random_uuid(), 'ING_021', 'ACTIVE', 'galangal', 'ข่า', 'ข่าซอยให้ความหอมเผ็ดร้อน', '/assets/images/ingredients/galangal.png', 6, 30, 6, 21, 'basic', NOW(), NOW()),
    (gen_random_uuid(), 'ING_022', 'ACTIVE', 'shallot', 'หอมแดง', 'หอมแดงซอยให้ความหอมคม', '/assets/images/ingredients/shallot.png', 5, 50, 10, 22, 'basic', NOW(), NOW()),
    (gen_random_uuid(), 'ING_023', 'ACTIVE', 'cilantro', 'ผักชี', 'ผักชีสดเพิ่มความหอมสดชื่น', '/assets/images/ingredients/cilantro.png', 4, 60, 12, 23, 'basic', NOW(), NOW()),
    (gen_random_uuid(), 'ING_024', 'ACTIVE', 'mint', 'สะระแหน่', 'สะระแหน่สดให้ความเย็นสดชื่น', '/assets/images/ingredients/mint.png', 4, 50, 10, 24, 'basic', NOW(), NOW()),
    (gen_random_uuid(), 'ING_025', 'ACTIVE', 'pork_mince', 'หมูสับ', 'หมูสับคุณภาพสำหรับลาบและน้ำตก', '/assets/images/ingredients/pork_mince.png', 20, 30, 6, 25, 'premium', NOW(), NOW()),
    (gen_random_uuid(), 'ING_026', 'ACTIVE', 'beef_mince', 'เนื้อวัวสับ', 'เนื้อวัวสับสำหรับลาบเนื้อ', '/assets/images/ingredients/beef_mince.png', 30, 25, 5, 26, 'premium', NOW(), NOW()),
    (gen_random_uuid(), 'ING_027', 'ACTIVE', 'rice_powder', 'ข้าวคั่ว', 'ข้าวคั่วบดหยาบให้ความหอมมัน', '/assets/images/ingredients/rice_powder.png', 10, 40, 8, 27, 'premium', NOW(), NOW()),
    (gen_random_uuid(), 'ING_028', 'ACTIVE', 'tamarind', 'มะขามเปียก', 'มะขามเปียกให้ความเปรี้ยวเข้มข้น', '/assets/images/ingredients/tamarind.png', 12, 30, 6, 28, 'premium', NOW(), NOW()),
    (gen_random_uuid(), 'ING_029', 'ACTIVE', 'chili_flakes', 'พริกป่น', 'พริกป่นเผ็ดจัดจ้านสำหรับยำและลาบ', '/assets/images/ingredients/chili_flakes.png', 8, 40, 8, 29, 'basic', NOW(), NOW()),
    (gen_random_uuid(), 'ING_030', 'ACTIVE', 'lime_juice', 'น้ำมะนาว', 'น้ำมะนาวคั้นสดให้ความเปรี้ยวสดชื่น', '/assets/images/ingredients/lime_juice.png', 6, 40, 8, 30, 'basic', NOW(), NOW())
ON CONFLICT ("ItemKey") DO NOTHING;

-- 2) Menu Recipes ใหม่ (ยำ / ลาบ / น้ำตก / ต้มแซ่บ)
INSERT INTO public."MenuRecipes" ("PK", "Code", "Status", "MenuKey", "DisplayName", "SortOrder", "IsActive", "CreatedDate", "UpdatedDate")
VALUES
    (gen_random_uuid(), 'MENU_009', 'ACTIVE', 'yum_wun_sen', 'ยำวุ้นเส้น', 9, true, NOW(), NOW()),
    (gen_random_uuid(), 'MENU_010', 'ACTIVE', 'larb_moo', 'ลาบหมู', 10, true, NOW(), NOW()),
    (gen_random_uuid(), 'MENU_011', 'ACTIVE', 'namtok_moo', 'น้ำตกหมู', 11, true, NOW(), NOW()),
    (gen_random_uuid(), 'MENU_012', 'ACTIVE', 'tom_saep', 'ต้มแซ่บ', 12, true, NOW(), NOW())
ON CONFLICT ("MenuKey") DO UPDATE SET
    "DisplayName" = EXCLUDED."DisplayName",
    "SortOrder" = EXCLUDED."SortOrder",
    "IsActive" = EXCLUDED."IsActive",
    "Status" = EXCLUDED."Status",
    "UpdatedDate" = NOW();

-- 3) MenuRecipeIngredients สำหรับเมนูใหม่ (จำนวนช้อน)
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
        -- yum_wun_sen (ยำวุ้นเส้น) - เปรี้ยวเผ็ดหวาน
        ('yum_wun_sen', 'chili_flakes', 2),
        ('yum_wun_sen', 'lime_juice', 2),
        ('yum_wun_sen', 'fish', 1),
        ('yum_wun_sen', 'sugar', 1),
        ('yum_wun_sen', 'shallot', 1),
        ('yum_wun_sen', 'cilantro', 1),
        ('yum_wun_sen', 'mint', 1),
        -- larb_moo (ลาบหมู) - รสเข้มข้น หอมข้าวคั่ว
        ('larb_moo', 'pork_mince', 3),
        ('larb_moo', 'chili_flakes', 2),
        ('larb_moo', 'lime_juice', 2),
        ('larb_moo', 'fish', 1),
        ('larb_moo', 'rice_powder', 1),
        ('larb_moo', 'shallot', 1),
        ('larb_moo', 'mint', 1),
        ('larb_moo', 'cilantro', 1),
        -- namtok_moo (น้ำตกหมู) - เผ็ดจัด หอมหอมแดง
        ('namtok_moo', 'pork_mince', 3),
        ('namtok_moo', 'chili_flakes', 3),
        ('namtok_moo', 'lime_juice', 2),
        ('namtok_moo', 'fish', 1),
        ('namtok_moo', 'rice_powder', 1),
        ('namtok_moo', 'shallot', 2),
        ('namtok_moo', 'mint', 1),
        -- tom_saep (ต้มแซ่บ) - เปรี้ยวเผ็ดร้อน ตะไคร้ ข่า ใบมะกรูด
        ('tom_saep', 'pork_mince', 2),
        ('tom_saep', 'chili_flakes', 2),
        ('tom_saep', 'tamarind', 2),
        ('tom_saep', 'fish', 1),
        ('tom_saep', 'lemongrass', 1),
        ('tom_saep', 'galangal', 1),
        ('tom_saep', 'kaffir_lime_leaf', 1),
        ('tom_saep', 'shallot', 1),
        ('tom_saep', 'cilantro', 1)
) AS line("MenuKey", "ItemKey", "Quantity")
JOIN public."MenuRecipes" r ON r."MenuKey" = line."MenuKey" AND r."Status" = 'ACTIVE'
JOIN public."Ingredients" i ON i."ItemKey" = line."ItemKey" AND i."Status" = 'ACTIVE'
ON CONFLICT ("MenuRecipePK", "IngredientPK") DO UPDATE SET
    "ItemKey" = EXCLUDED."ItemKey",
    "Quantity" = EXCLUDED."Quantity",
    "Status" = 'ACTIVE',
    "UpdatedDate" = NOW();

-- 4) Verify: รายชื่อเมนูทั้งหมดพร้อมจำนวนวัตถุดิบ
SELECT r."MenuKey", r."DisplayName" AS menu_name, COUNT(l."PK") AS ingredient_count, SUM(l."Quantity") AS total_spoons
FROM public."MenuRecipes" r
LEFT JOIN public."MenuRecipeIngredients" l ON l."MenuRecipePK" = r."PK" AND l."Status" = 'ACTIVE'
WHERE r."Status" = 'ACTIVE'
GROUP BY r."PK", r."MenuKey", r."DisplayName", r."SortOrder"
ORDER BY r."SortOrder";

-- 5) Verify: รายละเอียดวัตถุดิบของเมนูใหม่
SELECT r."DisplayName" AS menu, l."ItemKey", l."Quantity"
FROM public."MenuRecipeIngredients" l
JOIN public."MenuRecipes" r ON r."PK" = l."MenuRecipePK"
WHERE r."MenuKey" IN ('yum_wun_sen','larb_moo','namtok_moo','tom_saep')
  AND r."Status" = 'ACTIVE' AND l."Status" = 'ACTIVE'
ORDER BY r."SortOrder", l."Quantity" DESC;
