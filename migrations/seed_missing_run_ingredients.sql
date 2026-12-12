-- Seed missing run ingredients + backfill starting stock for existing players
-- Run AFTER seed_ingredients.sql (contains the same rows for fresh databases)
-- ItemKey ต้องตรงกับ engine ฝั่ง frontend เป๊ะ: mango, saltedCrab, freshShrimp, msg, garlic

INSERT INTO public."Ingredients" ("PK", "Code", "Status", "ItemKey", "DisplayName", "Description", "ImageUrl", "PricePerUnit", "BaseMaxQuantity", "MaxQuantityPerLevel", "SortOrder", "Category", "CreatedDate", "UpdatedDate")
VALUES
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

-- Backfill: สร้าง PlayerIngredients ให้ผู้เล่นเดิมที่ยังไม่มีแถว (ไม่ทับของเดิม)
-- กลุ่ม basic ได้สต็อกเริ่มต้น, กลุ่ม premium เริ่ม 0 (ซื้อเพิ่มได้จาก shop)
INSERT INTO public."PlayerIngredients" ("PK", "PlayerPK", "IngredientPK", "ItemKey", "Quantity", "Code", "Status", "CreatedDate", "UpdatedDate")
SELECT gen_random_uuid(), u."Id", i."PK", i."ItemKey",
    CASE i."ItemKey"
        WHEN 'mango' THEN 20
        WHEN 'msg' THEN 30
        WHEN 'garlic' THEN 20
        ELSE 0
    END,
    'PING_' || u."Id" || '_' || i."ItemKey", 'ACTIVE', NOW(), NOW()
FROM public."Users" u
CROSS JOIN public."Ingredients" i
WHERE u."IsSuspended" = false
  AND i."Status" = 'ACTIVE'
  AND i."ItemKey" IN ('mango', 'saltedCrab', 'freshShrimp', 'msg', 'garlic')
  AND NOT EXISTS (
      SELECT 1 FROM public."PlayerIngredients" pi
      WHERE pi."PlayerPK" = u."Id" AND pi."ItemKey" = i."ItemKey"
  );

-- Verify
SELECT u."Email", pi."ItemKey", pi."Quantity", i."DisplayName", i."Category"
FROM public."PlayerIngredients" pi
JOIN public."Users" u ON u."Id" = pi."PlayerPK"
JOIN public."Ingredients" i ON i."ItemKey" = pi."ItemKey"
WHERE u."IsSuspended" = false
  AND pi."ItemKey" IN ('mango', 'saltedCrab', 'freshShrimp', 'msg', 'garlic')
ORDER BY u."Email", i."SortOrder";
