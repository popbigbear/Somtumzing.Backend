-- ============================================================
-- Player Attributes: รถเข็น (CART) + ตัวละคร (PLAYER)
-- รันไฟล์นี้บน database จริงครั้งเดียว (idempotent — รันซ้ำได้)
-- ลำดับ: create_player_attributes.sql -> seed_attributes.sql -> seed_card_attribute_mods.sql
-- Design: docs/Player-Attributes-Design.md
-- PermanentValue = BaseValue + (Level - 1) * GrowthPerLevel
-- Effective = clamp(Permanent * (1 + sum(PercentMods)/100) + sum(FlatMods), Min, Max)
-- ============================================================

-- 1) Master: Attributes (12 ค่า — 6 รถเข็น + 6 ตัวละคร)
CREATE TABLE IF NOT EXISTS public."Attributes" (
    "PK" UUID NOT NULL DEFAULT gen_random_uuid(),
    "Code" VARCHAR(40) NOT NULL,
    "Status" VARCHAR(24) NOT NULL DEFAULT 'ACTIVE',
    "AttributeKey" VARCHAR(64) NOT NULL,
    "DisplayName" VARCHAR(160) NOT NULL,
    "Description" TEXT,
    "ImageUrl" VARCHAR(500),
    "AttributeGroup" VARCHAR(16) NOT NULL DEFAULT 'PLAYER',
    "ValueType" VARCHAR(16) NOT NULL DEFAULT 'PERCENT',
    "BaseValue" NUMERIC(12,2) NOT NULL DEFAULT 100,
    "GrowthPerLevel" NUMERIC(12,2) NOT NULL DEFAULT 2,
    "MaxLevel" INTEGER NOT NULL DEFAULT 20,
    "MinValue" NUMERIC(12,2) NOT NULL DEFAULT 0,
    "MaxValue" NUMERIC(12,2) NOT NULL DEFAULT 250,
    "LevelUpCost" NUMERIC(20,4) NOT NULL DEFAULT 150,
    "SortOrder" INTEGER NOT NULL DEFAULT 0,
    "CreatedDate" TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    "UpdatedDate" TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    "CreatedBy" UUID,
    "UpdatedBy" UUID,
    CONSTRAINT "PK_Attributes" PRIMARY KEY ("PK"),
    CONSTRAINT "UK_Attributes_AttributeKey" UNIQUE ("AttributeKey"),
    CONSTRAINT "UK_Attributes_Code" UNIQUE ("Code"),
    CONSTRAINT "CK_Attributes_Status" CHECK ("Status" IN ('ACTIVE', 'INACTIVE')),
    CONSTRAINT "CK_Attributes_Group" CHECK ("AttributeGroup" IN ('CART', 'PLAYER')),
    CONSTRAINT "CK_Attributes_ValueType" CHECK ("ValueType" IN ('PERCENT', 'FLAT'))
);

CREATE INDEX IF NOT EXISTS "IX_Attributes_Status" ON public."Attributes" ("Status");
CREATE INDEX IF NOT EXISTS "IX_Attributes_Group" ON public."Attributes" ("AttributeGroup");

COMMENT ON TABLE public."Attributes" IS 'Master data: attribute รถเข็น (CART) และตัวละคร (PLAYER)';
COMMENT ON COLUMN public."Attributes"."BaseValue" IS 'ค่าตั้งต้นที่เลเวล 1 (PERCENT มักเป็น 100, tip_chance เป็น 5)';
COMMENT ON COLUMN public."Attributes"."GrowthPerLevel" IS 'ค่าที่เพิ่มต่อเลเวล: Permanent = Base + (Level-1) x Growth';
COMMENT ON COLUMN public."Attributes"."LevelUpCost" IS 'ราคาเลเวลถัดไป (coins) = LevelUpCost x Level ปัจจุบัน';

-- 2) สถานะผู้เล่น: เลเวลต่อ attribute
CREATE TABLE IF NOT EXISTS public."PlayerAttributes" (
    "PK" UUID NOT NULL DEFAULT gen_random_uuid(),
    "Code" VARCHAR(40) NOT NULL,
    "Status" VARCHAR(24) NOT NULL DEFAULT 'ACTIVE',
    "PlayerPK" UUID NOT NULL REFERENCES public."Users" ("Id") ON DELETE RESTRICT,
    "AttributePK" UUID NOT NULL REFERENCES public."Attributes" ("PK") ON DELETE RESTRICT,
    "AttributeKey" VARCHAR(64) NOT NULL,
    "Level" INTEGER NOT NULL DEFAULT 1,
    "CreatedDate" TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    "UpdatedDate" TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    "CreatedBy" UUID,
    "UpdatedBy" UUID,
    CONSTRAINT "PK_PlayerAttributes" PRIMARY KEY ("PK"),
    CONSTRAINT "UK_PlayerAttributes_Code" UNIQUE ("Code"),
    CONSTRAINT "UK_PlayerAttributes_Player_Attribute" UNIQUE ("PlayerPK", "AttributePK"),
    CONSTRAINT "CK_PlayerAttributes_Status" CHECK ("Status" IN ('ACTIVE', 'INACTIVE')),
    CONSTRAINT "CK_PlayerAttributes_Level" CHECK ("Level" >= 1)
);

CREATE INDEX IF NOT EXISTS "IX_PlayerAttributes_PlayerPK" ON public."PlayerAttributes" ("PlayerPK");
CREATE INDEX IF NOT EXISTS "IX_PlayerAttributes_AttributeKey" ON public."PlayerAttributes" ("AttributeKey");

COMMENT ON TABLE public."PlayerAttributes" IS 'เลเวล attribute ของผู้เล่น (lazy-init เลเวล 1 ทุกตัวเมื่อเรียกครั้งแรก)';
COMMENT ON COLUMN public."PlayerAttributes"."AttributeKey" IS 'Denormalized จาก Attributes.AttributeKey (pattern เดียวกับ PlayerIngredients.ItemKey)';

-- 3) การ์ดแก้ attribute ใด แบบไหน ค่าเท่าไร (ทั้งบวก support และลบ sabotage)
CREATE TABLE IF NOT EXISTS public."SabotageCardAttributeMods" (
    "PK" UUID NOT NULL DEFAULT gen_random_uuid(),
    "Code" VARCHAR(40) NOT NULL,
    "Status" VARCHAR(24) NOT NULL DEFAULT 'ACTIVE',
    "SabotageCardPK" UUID NOT NULL REFERENCES public."SabotageCards" ("PK") ON DELETE RESTRICT,
    "AttributePK" UUID NOT NULL REFERENCES public."Attributes" ("PK") ON DELETE RESTRICT,
    "AttributeKey" VARCHAR(64) NOT NULL,
    "ModType" VARCHAR(16) NOT NULL DEFAULT 'PERCENT',
    "Value" NUMERIC(12,2) NOT NULL DEFAULT 0,
    "CreatedDate" TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    "UpdatedDate" TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    "CreatedBy" UUID,
    "UpdatedBy" UUID,
    CONSTRAINT "PK_SabotageCardAttributeMods" PRIMARY KEY ("PK"),
    CONSTRAINT "UK_SabotageCardAttributeMods_Code" UNIQUE ("Code"),
    CONSTRAINT "UK_SabotageCardAttributeMods_Card_Attr_Type" UNIQUE ("SabotageCardPK", "AttributePK", "ModType"),
    CONSTRAINT "CK_SabotageCardAttributeMods_Status" CHECK ("Status" IN ('ACTIVE', 'INACTIVE')),
    CONSTRAINT "CK_SabotageCardAttributeMods_ModType" CHECK ("ModType" IN ('PERCENT', 'FLAT'))
);

CREATE INDEX IF NOT EXISTS "IX_SabotageCardAttributeMods_CardPK" ON public."SabotageCardAttributeMods" ("SabotageCardPK");
CREATE INDEX IF NOT EXISTS "IX_SabotageCardAttributeMods_AttributePK" ON public."SabotageCardAttributeMods" ("AttributePK");

COMMENT ON TABLE public."SabotageCardAttributeMods" IS 'การ์ด 1 ใบแก้ attribute ไหน: PERCENT = % ของค่าถาวร, FLAT = บวกตรง ๆ (ค่าลบคือ debuff)';

-- 4) ประวัติการ์ดที่เล่นจริงในแต่ละรัน (effective attributes คำนวณจากแถวที่ยัง ACTIVE และไม่หมดอายุ)
CREATE TABLE IF NOT EXISTS public."RunCardInstances" (
    "PK" UUID NOT NULL DEFAULT gen_random_uuid(),
    "Code" VARCHAR(40) NOT NULL,
    "Status" VARCHAR(24) NOT NULL DEFAULT 'ACTIVE',
    "SessionPK" UUID NOT NULL REFERENCES public."GameSessions" ("PK") ON DELETE RESTRICT,
    "SabotageCardPK" UUID NOT NULL REFERENCES public."SabotageCards" ("PK") ON DELETE RESTRICT,
    "PlayedByUserPK" UUID NOT NULL REFERENCES public."Users" ("Id") ON DELETE RESTRICT,
    "PlayedAt" TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    "ExpiresAt" TIMESTAMPTZ,
    "EffectSnapshot" JSONB NOT NULL DEFAULT '{}'::jsonb,
    "CreatedDate" TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    "UpdatedDate" TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    "CreatedBy" UUID,
    "UpdatedBy" UUID,
    CONSTRAINT "PK_RunCardInstances" PRIMARY KEY ("PK"),
    CONSTRAINT "UK_RunCardInstances_Code" UNIQUE ("Code"),
    CONSTRAINT "CK_RunCardInstances_Status" CHECK ("Status" IN ('ACTIVE', 'REMOVED'))
);

CREATE INDEX IF NOT EXISTS "IX_RunCardInstances_SessionPK" ON public."RunCardInstances" ("SessionPK");
CREATE INDEX IF NOT EXISTS "IX_RunCardInstances_Session_Expires" ON public."RunCardInstances" ("SessionPK", "ExpiresAt");

COMMENT ON TABLE public."RunCardInstances" IS 'การ์ดที่เล่นจริงกลางรัน: ExpiresAt NULL = อยู่จนจบรัน, EffectSnapshot = mods ณ เวลาที่เล่น';
COMMENT ON COLUMN public."RunCardInstances"."EffectSnapshot" IS 'JSON ของ mods ตอนเล่น เช่น [{"attributeKey":"cart_speed","modType":"PERCENT","value":25}]';
