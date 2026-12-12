-- ============================================================
-- Menu Recipes: สูตรประจำเมนู (วัตถุดิบหลักต่อเมนู, หน่วย = ช้อน)
-- รันไฟล์นี้บน database จริงครั้งเดียว (idempotent — รันซ้ำได้ ไม่สร้างแถวซ้ำ)
-- ลำดับที่แนะนำ: รัน script นี้ -> deploy/restart backend -> deploy frontend
-- Backend จะส่ง menuRecipes ไปกับ GET /api/v1/stages/{stageId}/config และ GET /api/v1/config
-- หมายเหตุ: ใช้เฉพาะวัตถุดิบหลัก 12 ตัวที่ frontend engine ใส่ครกได้
-- (chili, lime, fish, sugar, fermented, mango, saltedCrab, freshShrimp, msg, tomato, longbean, garlic)
-- ItemKey ในตารางนี้เป็นคีย์ฝั่ง backend (เช่น longbean) — frontend map ให้เอง (longbean -> longBean)
-- ============================================================

-- 1) สร้างตาราง MenuRecipes / MenuRecipeIngredients (ตรงกับ EF model ใน GameDbContext)
CREATE TABLE IF NOT EXISTS public."MenuRecipes" (
    "PK" UUID NOT NULL DEFAULT gen_random_uuid(),
    "Code" VARCHAR(40) NOT NULL,
    "Status" VARCHAR(24) NOT NULL DEFAULT 'ACTIVE',
    "MenuKey" VARCHAR(64) NOT NULL,
    "DisplayName" VARCHAR(160) NOT NULL,
    "SortOrder" INTEGER NOT NULL DEFAULT 0,
    "IsActive" BOOLEAN NOT NULL DEFAULT true,
    "CreatedDate" TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    "UpdatedDate" TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    "CreatedBy" UUID,
    "UpdatedBy" UUID,
    CONSTRAINT "PK_MenuRecipes" PRIMARY KEY ("PK"),
    CONSTRAINT "UK_MenuRecipes_MenuKey" UNIQUE ("MenuKey"),
    CONSTRAINT "UK_MenuRecipes_Code" UNIQUE ("Code"),
    CONSTRAINT "CK_MenuRecipes_Status" CHECK ("Status" IN ('ACTIVE', 'INACTIVE'))
);

CREATE TABLE IF NOT EXISTS public."MenuRecipeIngredients" (
    "PK" UUID NOT NULL DEFAULT gen_random_uuid(),
    "Code" VARCHAR(40) NOT NULL,
    "Status" VARCHAR(24) NOT NULL DEFAULT 'ACTIVE',
    "MenuRecipePK" UUID NOT NULL REFERENCES public."MenuRecipes" ("PK") ON DELETE RESTRICT,
    "IngredientPK" UUID NOT NULL REFERENCES public."Ingredients" ("PK") ON DELETE RESTRICT,
    "ItemKey" VARCHAR(64) NOT NULL,
    "Quantity" INTEGER NOT NULL DEFAULT 0,
    "CreatedDate" TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    "UpdatedDate" TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    "CreatedBy" UUID,
    "UpdatedBy" UUID,
    CONSTRAINT "PK_MenuRecipeIngredients" PRIMARY KEY ("PK"),
    CONSTRAINT "UK_MenuRecipeIngredients_Code" UNIQUE ("Code"),
    CONSTRAINT "UK_MenuRecipeIngredients_Recipe_Ingredient" UNIQUE ("MenuRecipePK", "IngredientPK"),
    CONSTRAINT "CK_MenuRecipeIngredients_Status" CHECK ("Status" IN ('ACTIVE', 'INACTIVE')),
    CONSTRAINT "CK_MenuRecipeIngredients_Quantity" CHECK ("Quantity" >= 0)
);

CREATE INDEX IF NOT EXISTS "IX_MenuRecipeIngredients_MenuRecipePK" ON public."MenuRecipeIngredients" ("MenuRecipePK");

COMMENT ON TABLE public."MenuRecipes" IS 'สูตรประจำเมนู (1 แถว = 1 เมนู)';
COMMENT ON TABLE public."MenuRecipeIngredients" IS 'วัตถุดิบต่อเมนู: ItemKey + Quantity (จำนวนช้อน)';

-- 2) เติมวัตถุดิบหลักที่สูตรใช้ ถ้ายังไม่มีใน Ingredients (DO NOTHING = ไม่ทับข้อมูลเดิมใน DB จริงเด็ดขาด)
INSERT INTO public."Ingredients" ("PK", "Code", "Status", "ItemKey", "DisplayName", "Description", "ImageUrl", "PricePerUnit", "BaseMaxQuantity", "MaxQuantityPerLevel", "SortOrder", "Category", "CreatedDate", "UpdatedDate")
VALUES
(gen_random_uuid(), 'ING_001', 'ACTIVE', 'chili', 'พริกขี้หนู', 'พริกเผาให้ความเผ็ด', '/assets/images/ingredients/chili.png', 5, 50, 10, 1, 'basic', NOW(), NOW()),
(gen_random_uuid(), 'ING_002', 'ACTIVE', 'lime', 'มะนาว', 'น้ำมะนาวให้ความเปรี้ยวสดชื่น', '/assets/images/ingredients/lime.png', 5, 50, 10, 2, 'basic', NOW(), NOW()),
(gen_random_uuid(), 'ING_003', 'ACTIVE', 'fish', 'น้ำปลา', 'น้ำปลาคุณภาพดี ให้ความเค็มอร่อย', '/assets/images/ingredients/fish.png', 10, 30, 8, 3, 'basic', NOW(), NOW()),
(gen_random_uuid(), 'ING_004', 'ACTIVE', 'sugar', 'น้ำตาลปี๊บ', 'น้ำตาลปี๊บให้ความหวานมัน', '/assets/images/ingredients/sugar.png', 5, 50, 10, 4, 'basic', NOW(), NOW()),
(gen_random_uuid(), 'ING_005', 'ACTIVE', 'fermented', 'ปลาร้า', 'ปลาร้าให้กลิ่นหอมและความนัว', '/assets/images/ingredients/fermented.png', 8, 40, 8, 5, 'basic', NOW(), NOW()),
(gen_random_uuid(), 'ING_006', 'ACTIVE', 'tomato', 'มะเขือเทศ', 'มะเขือเทศสุก ให้ความเปรี้ยวหวาน', '/assets/images/ingredients/tomato.png', 12, 20, 5, 6, 'premium', NOW(), NOW()),
(gen_random_uuid(), 'ING_007', 'ACTIVE', 'longbean', 'ถั่วฝักยาว', 'ถั่วฝักยาวอ่อน', '/assets/images/ingredients/longbean.png', 15, 15, 5, 7, 'premium', NOW(), NOW()),
(gen_random_uuid(), 'ING_014', 'ACTIVE', 'mango', 'มะม่วง', 'มะม่วงเปรี้ยวเพิ่มรสจัดจ้าน', '/assets/images/ingredients/mango.png', 8, 30, 8, 14, 'basic', NOW(), NOW()),
(gen_random_uuid(), 'ING_015', 'ACTIVE', 'saltedCrab', 'ปูดอง', 'ปูดองเค็มมันเพิ่มความนัว', '/assets/images/ingredients/saltedCrab.png', 25, 15, 5, 15, 'premium', NOW(), NOW()),
(gen_random_uuid(), 'ING_016', 'ACTIVE', 'freshShrimp', 'กุ้งสด', 'กุ้งสดเนื้อเด้ง', '/assets/images/ingredients/freshShrimp.png', 20, 15, 5, 16, 'premium', NOW(), NOW()),
(gen_random_uuid(), 'ING_017', 'ACTIVE', 'msg', 'ผงชูรส', 'ผงชูรสเพิ่มความนัวกลมกล่อม', '/assets/images/ingredients/msg.png', 5, 50, 10, 17, 'basic', NOW(), NOW()),
(gen_random_uuid(), 'ING_018', 'ACTIVE', 'garlic', 'กระเทียม', 'กระเทียมสดเพิ่มความหอม', '/assets/images/ingredients/garlic.png', 5, 30, 8, 18, 'basic', NOW(), NOW())
ON CONFLICT ("ItemKey") DO NOTHING;

-- 3) เมนู (สูตรประจำเมนู — ปรับจำนวนช้อนได้ที่นี่ / ในตาราง MenuRecipeIngredients)
INSERT INTO public."MenuRecipes" ("PK", "Code", "Status", "MenuKey", "DisplayName", "SortOrder", "IsActive", "CreatedDate", "UpdatedDate")
VALUES
(gen_random_uuid(), 'MENU_001', 'ACTIVE', 'somtam_thai', 'ส้มตำไทย', 1, true, NOW(), NOW()),
(gen_random_uuid(), 'MENU_002', 'ACTIVE', 'somtam_plara', 'ส้มตำปูปลาร้า', 2, true, NOW(), NOW()),
(gen_random_uuid(), 'MENU_003', 'ACTIVE', 'somtam_poo', 'ส้มตำปู', 3, true, NOW(), NOW()),
(gen_random_uuid(), 'MENU_004', 'ACTIVE', 'somtam_mango', 'ส้มตำมะม่วง', 4, true, NOW(), NOW()),
(gen_random_uuid(), 'MENU_005', 'ACTIVE', 'somtam_shrimp', 'ส้มตำกุ้งสด', 5, true, NOW(), NOW()),
(gen_random_uuid(), 'MENU_006', 'ACTIVE', 'somtam_corn', 'ส้มตำข้าวโพด', 6, true, NOW(), NOW()),
(gen_random_uuid(), 'MENU_007', 'ACTIVE', 'somtam_fruit', 'ส้มตำผลไม้', 7, true, NOW(), NOW()),
(gen_random_uuid(), 'MENU_008', 'ACTIVE', 'somtam_spicy', 'ส้มตำเผ็ดพิเศษ', 8, true, NOW(), NOW())
ON CONFLICT ("MenuKey") DO UPDATE SET
    "DisplayName" = EXCLUDED."DisplayName",
    "SortOrder" = EXCLUDED."SortOrder",
    "IsActive" = EXCLUDED."IsActive",
    "Status" = EXCLUDED."Status",
    "UpdatedDate" = NOW();

-- 4) วัตถุดิบต่อเมนู (MenuKey, ItemKey, จำนวนช้อน)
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
FROM public."MenuRecipes" r
JOIN (
    VALUES
        -- ส้มตำไทย: พริก 3 / มะนาว 2 / น้ำปลา 2 / น้ำตาล 2 / มะเขือเทศ 1 / ถั่วฝักยาว 1 / ผงชูรส 1 / กระเทียม 1
        ('somtam_thai', 'chili', 3), ('somtam_thai', 'lime', 2), ('somtam_thai', 'fish', 2), ('somtam_thai', 'sugar', 2),
        ('somtam_thai', 'tomato', 1), ('somtam_thai', 'longbean', 1), ('somtam_thai', 'msg', 1), ('somtam_thai', 'garlic', 1),
        -- ส้มตำปูปลาร้า: พริก 3 / ปลาร้า 3 / ปูดอง 2 / ถั่วฝักยาว 2 / มะนาว 1 / น้ำปลา 1 / น้ำตาล 1 / มะเขือเทศ 1 / ผงชูรส 1
        ('somtam_plara', 'chili', 3), ('somtam_plara', 'fermented', 3), ('somtam_plara', 'saltedCrab', 2), ('somtam_plara', 'longbean', 2),
        ('somtam_plara', 'lime', 1), ('somtam_plara', 'fish', 1), ('somtam_plara', 'sugar', 1), ('somtam_plara', 'tomato', 1), ('somtam_plara', 'msg', 1),
        -- ส้มตำปู: พริก 3 / ปูดอง 3 / มะนาว 2 / น้ำปลา 1 / น้ำตาล 1 / มะเขือเทศ 1 / ถั่วฝักยาว 1 / กระเทียม 1
        ('somtam_poo', 'chili', 3), ('somtam_poo', 'saltedCrab', 3), ('somtam_poo', 'lime', 2), ('somtam_poo', 'fish', 1),
        ('somtam_poo', 'sugar', 1), ('somtam_poo', 'tomato', 1), ('somtam_poo', 'longbean', 1), ('somtam_poo', 'garlic', 1),
        -- ส้มตำมะม่วง: มะม่วง 3 / พริก 2 / มะนาว 1 / น้ำปลา 1 / น้ำตาล 1 / มะเขือเทศ 1 / กระเทียม 1 / ผงชูรส 1
        ('somtam_mango', 'mango', 3), ('somtam_mango', 'chili', 2), ('somtam_mango', 'lime', 1), ('somtam_mango', 'fish', 1),
        ('somtam_mango', 'sugar', 1), ('somtam_mango', 'tomato', 1), ('somtam_mango', 'garlic', 1), ('somtam_mango', 'msg', 1),
        -- ส้มตำกุ้งสด: กุ้งสด 3 / พริก 2 / มะนาว 2 / น้ำปลา 2 / น้ำตาล 1 / มะเขือเทศ 1 / กระเทียม 1
        ('somtam_shrimp', 'freshShrimp', 3), ('somtam_shrimp', 'chili', 2), ('somtam_shrimp', 'lime', 2), ('somtam_shrimp', 'fish', 2),
        ('somtam_shrimp', 'sugar', 1), ('somtam_shrimp', 'tomato', 1), ('somtam_shrimp', 'garlic', 1),
        -- ส้มตำข้าวโพด: พริก 2 / น้ำตาล 2 / มะเขือเทศ 2 / มะนาว 1 / น้ำปลา 1 / ถั่วฝักยาว 1 / ผงชูรส 1
        ('somtam_corn', 'chili', 2), ('somtam_corn', 'sugar', 2), ('somtam_corn', 'tomato', 2), ('somtam_corn', 'lime', 1),
        ('somtam_corn', 'fish', 1), ('somtam_corn', 'longbean', 1), ('somtam_corn', 'msg', 1),
        -- ส้มตำผลไม้: พริก 2 / มะนาว 2 / น้ำตาล 2 / มะม่วง 2 / น้ำปลา 1 / มะเขือเทศ 1
        ('somtam_fruit', 'chili', 2), ('somtam_fruit', 'lime', 2), ('somtam_fruit', 'sugar', 2), ('somtam_fruit', 'mango', 2),
        ('somtam_fruit', 'fish', 1), ('somtam_fruit', 'tomato', 1),
        -- ส้มตำเผ็ดพิเศษ: พริก 4 / ปลาร้า 2 / มะนาว 1 / น้ำปลา 1 / น้ำตาล 1 / ผงชูรส 1 / กระเทียม 1 / ถั่วฝักยาว 1
        ('somtam_spicy', 'chili', 4), ('somtam_spicy', 'fermented', 2), ('somtam_spicy', 'lime', 1), ('somtam_spicy', 'fish', 1),
        ('somtam_spicy', 'sugar', 1), ('somtam_spicy', 'msg', 1), ('somtam_spicy', 'garlic', 1), ('somtam_spicy', 'longbean', 1)
) AS line("MenuKey", "ItemKey", "Quantity")
  ON r."MenuKey" = line."MenuKey"
JOIN public."Ingredients" i
  ON i."ItemKey" = line."ItemKey" AND i."Status" = 'ACTIVE'
ON CONFLICT ("MenuRecipePK", "IngredientPK") DO UPDATE SET
    "ItemKey" = EXCLUDED."ItemKey",
    "Quantity" = EXCLUDED."Quantity",
    "Status" = 'ACTIVE',
    "UpdatedDate" = NOW();

-- 5) Verify: ต้องได้ 8 เมนู และทุกเมนูมีวัตถุดิบ
SELECT r."MenuKey", r."DisplayName", COUNT(l."PK") AS ingredient_lines,
       SUM(l."Quantity") AS total_spoons
FROM public."MenuRecipes" r
LEFT JOIN public."MenuRecipeIngredients" l ON l."MenuRecipePK" = r."PK" AND l."Status" = 'ACTIVE'
WHERE r."Status" = 'ACTIVE'
GROUP BY r."MenuKey", r."DisplayName", r."SortOrder"
ORDER BY r."SortOrder";

SELECT r."DisplayName" AS dish, l."ItemKey", l."Quantity"
FROM public."MenuRecipeIngredients" l
JOIN public."MenuRecipes" r ON r."PK" = l."MenuRecipePK"
ORDER BY r."SortOrder", l."Quantity" DESC;
