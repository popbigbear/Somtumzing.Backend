-- ============================================================
-- Stage Menu Recipes: ผูกสูตรอาหาร (MenuRecipe) กับแต่ละด่าน (Stage)
-- รันไฟล์นี้บน database จริงครั้งเดียว (idempotent — รันซ้ำได้ ไม่สร้างแถวซ้ำ)
-- หลักการ: แต่ละด่านมีเมนูที่สุ่มได้ต่างกัน ถ้าไม่ระบุเมนูสำหรับด่านนั้น
--           ระบบจะ fallback ใช้เมนูทั้งหมด (พฤติกรรมเดิม)
-- ============================================================

-- 1) สร้างตาราง StageMenuRecipes (ตรงกับ EF model ConfigureStageMenuRecipe)
CREATE TABLE IF NOT EXISTS public."StageMenuRecipes" (
    "PK" UUID NOT NULL DEFAULT gen_random_uuid(),
    "Code" VARCHAR(40) NOT NULL,
    "Status" VARCHAR(24) NOT NULL DEFAULT 'ACTIVE',
    "StagePK" UUID NOT NULL REFERENCES public."Stages" ("PK") ON DELETE RESTRICT,
    "MenuRecipePK" UUID NOT NULL REFERENCES public."MenuRecipes" ("PK") ON DELETE RESTRICT,
    "SortOrder" INTEGER NOT NULL DEFAULT 0,
    "IsActive" BOOLEAN NOT NULL DEFAULT true,
    "CreatedDate" TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    "UpdatedDate" TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    "CreatedBy" UUID,
    "UpdatedBy" UUID,
    CONSTRAINT "PK_StageMenuRecipes" PRIMARY KEY ("PK"),
    CONSTRAINT "UK_StageMenuRecipes_Code" UNIQUE ("Code"),
    CONSTRAINT "UK_StageMenuRecipes_Stage_Menu" UNIQUE ("StagePK", "MenuRecipePK"),
    CONSTRAINT "CK_StageMenuRecipes_Status" CHECK ("Status" IN ('ACTIVE', 'INACTIVE'))
);

CREATE INDEX IF NOT EXISTS "IX_StageMenuRecipes_StagePK" ON public."StageMenuRecipes" ("StagePK");
CREATE INDEX IF NOT EXISTS "IX_StageMenuRecipes_MenuRecipePK" ON public."StageMenuRecipes" ("MenuRecipePK");

-- 2) ผูกเมนูเริ่มต้นกับแต่ละด่าน (idempotent: INSERT ... ON CONFLICT DO NOTHING)
--    ด่านที่ไม่มีแถวในตารางนี้ frontend จะใช้เมนูทั้งหมด (fallback เดิม)
INSERT INTO public."StageMenuRecipes" ("PK", "Code", "Status", "StagePK", "MenuRecipePK", "SortOrder", "IsActive", "CreatedDate", "UpdatedDate")
SELECT
    gen_random_uuid(),
    'STGM_' || s."StageKey" || '_' || r."MenuKey",
    'ACTIVE',
    s."PK",
    r."PK",
    row_number() over (partition by s."PK" order by r."SortOrder"),
    true,
    NOW(),
    NOW()
FROM public."Stages" s
CROSS JOIN public."MenuRecipes" r
WHERE s."Status" = 'PUBLISHED'
  AND r."Status" = 'ACTIVE' AND r."IsActive" = true
  AND (
        -- market_novice (ด่าน 1): ตำพื้นฐาน + ลาบหมูง่าย ๆ
        (s."StageKey" = 'market_novice' AND r."MenuKey" IN ('somtam_thai','somtam_plara','somtam_poo','somtam_mango','larb_moo'))
     OR (s."StageKey" = 'night_market' AND r."MenuKey" IN ('somtam_plara','somtam_poo','somtam_spicy','somtam_shrimp','larb_moo','namtok_moo'))
     OR (s."StageKey" = 'festival_plaza' AND r."MenuKey" IN ('somtam_corn','somtam_fruit','somtam_spicy','somtam_thai','yum_wun_sen','tom_saep'))
     OR (s."StageKey" = 'tourist_zone' AND r."MenuKey" IN ('somtam_shrimp','somtam_fruit','somtam_mango','somtam_poo','yum_wun_sen','tom_saep'))
     OR (s."StageKey" = 'vip_district' AND r."MenuKey" IN ('somtam_spicy','somtam_shrimp','somtam_plara','somtam_fruit','larb_moo','namtok_moo','tom_saep'))
      )
ON CONFLICT ("StagePK", "MenuRecipePK") DO NOTHING;

-- 3) Verify
SELECT s."StageKey", s."DisplayName", r."MenuKey", r."DisplayName" AS menu_name, sm."SortOrder", sm."IsActive"
FROM public."StageMenuRecipes" sm
JOIN public."Stages" s ON s."PK" = sm."StagePK"
JOIN public."MenuRecipes" r ON r."PK" = sm."MenuRecipePK"
WHERE sm."Status" = 'ACTIVE' AND sm."IsActive" = true
ORDER BY s."SortOrder", sm."SortOrder";
