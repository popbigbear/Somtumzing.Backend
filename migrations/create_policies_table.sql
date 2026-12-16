-- Create Policies table (เอกสารนโยบาย/เงื่อนไขที่แสดงในเกม จัดการจากหน้า Admin > ข้อความนโยบาย)
-- รันซ้ำได้ปลอดภัย (idempotent)
-- สถานะ: DRAFT = ฉบับร่าง | PUBLISHED = เผยแพร่ (แสดงเมื่อ EffectiveFromUtc..EffectiveToUtc ครอบคลุมวันนี้) | RETIRED = เลิกใช้

CREATE TABLE IF NOT EXISTS public."Policies" (
    "PK" uuid NOT NULL DEFAULT gen_random_uuid(),
    "Code" varchar(40) NOT NULL,
    "CreatedDate" timestamptz NOT NULL DEFAULT CURRENT_TIMESTAMP,
    "CreatedBy" uuid NULL,
    "UpdatedDate" timestamptz NOT NULL DEFAULT CURRENT_TIMESTAMP,
    "UpdatedBy" uuid NULL,
    "Status" varchar(24) NOT NULL DEFAULT 'DRAFT'::character varying,
    "PolicyKey" varchar(64) NOT NULL,
    "Title" varchar(256) NOT NULL,
    "Version" varchar(32) NOT NULL,
    "Content" text NOT NULL,
    "EffectiveFromUtc" timestamptz NOT NULL,
    "EffectiveToUtc" timestamptz NULL,
    "PublishedDate" timestamptz NULL,
    "SortOrder" int4 NOT NULL DEFAULT 0,
    CONSTRAINT "CK_Policies_Status" CHECK (("Status")::text = ANY ((ARRAY['DRAFT'::character varying, 'PUBLISHED'::character varying, 'RETIRED'::character varying])::text[])),
    CONSTRAINT "PK_Policies" PRIMARY KEY ("PK"),
    CONSTRAINT "FK_Policies_Users_CreatedBy" FOREIGN KEY ("CreatedBy") REFERENCES public."Users"("Id") ON DELETE RESTRICT,
    CONSTRAINT "FK_Policies_Users_UpdatedBy" FOREIGN KEY ("UpdatedBy") REFERENCES public."Users"("Id") ON DELETE RESTRICT
);

CREATE UNIQUE INDEX IF NOT EXISTS "IX_Policies_Code" ON public."Policies" ("Code");
CREATE UNIQUE INDEX IF NOT EXISTS "IX_Policies_PolicyKey_Version" ON public."Policies" ("PolicyKey", "Version");
CREATE INDEX IF NOT EXISTS "IX_Policies_PolicyKey_Status_EffectiveFromUtc" ON public."Policies" ("PolicyKey", "Status", "EffectiveFromUtc");
CREATE INDEX IF NOT EXISTS "IX_Policies_CreatedBy" ON public."Policies" ("CreatedBy");
CREATE INDEX IF NOT EXISTS "IX_Policies_UpdatedBy" ON public."Policies" ("UpdatedBy");

-- ข้อมูลตัวอย่างฉบับร่าง (แก้เนื้อความ/วันที่จากหน้า Admin แล้วกดเผยแพร่)
INSERT INTO public."Policies" ("Code", "Status", "PolicyKey", "Title", "Version", "Content", "EffectiveFromUtc", "SortOrder")
VALUES
    ('POL-SEED-TERMS-1', 'DRAFT', 'TERMS_OF_SERVICE', 'เงื่อนไขการให้บริการ', '1.0',
     'ยินดีต้อนรับสู่ Somtumzing! (ตัวอย่างเนื้อความ — กรุณาแก้ไขจากหน้า Admin ก่อนเผยแพร่)' || chr(10) || chr(10) ||
     '1. ผู้เล่นต้องใช้งานเกมอย่างสุจริต ห้ามใช้โปรแกรมช่วยเล่นหรือกระทำการทุจริตใด ๆ' || chr(10) ||
     '2. ทรัพย์สินในเกม (เหรียญ เพชร ไอเทม) เป็นของผู้ให้บริการ ห้ามซื้อขายแลกเปลี่ยนนอกระบบ' || chr(10) ||
     '3. ผู้ให้บริการสงวนสิทธิ์ระงับบัญชีที่ละเมิดเงื่อนไขโดยไม่ต้องแจ้งให้ทราบล่วงหน้า',
     CURRENT_TIMESTAMP, 1),
    ('POL-SEED-PRIVACY-1', 'DRAFT', 'PRIVACY_POLICY', 'นโยบายความเป็นส่วนตัว', '1.0',
     'นโยบายความเป็นส่วนตัวของ Somtumzing (ตัวอย่างเนื้อความ — กรุณาแก้ไขจากหน้า Admin ก่อนเผยแพร่)' || chr(10) || chr(10) ||
     'เราเก็บข้อมูลบัญชีผู้ใช้ (ชื่อผู้ใช้ อีเมล สถิติการเล่น) เพื่อให้บริการเกมและปรับปรุงประสบการณ์การเล่นเท่านั้น',
     CURRENT_TIMESTAMP, 2)
-- ON CONFLICT แบบไม่ระบุเป้าหมาย: ข้ามแถวที่ชนดัชนี unique ใด ๆ (ทั้ง Code และ PolicyKey+Version)
-- กรณีมีเอกสาร (TERMS_OF_SERVICE, 1.0) อยู่ก่อนจากหน้า Admin จะข้ามแถว seed นั้นโดยไม่ error
ON CONFLICT DO NOTHING;

-- Verify
SELECT "PolicyKey", "Title", "Version", "Status", "EffectiveFromUtc", "EffectiveToUtc", "PublishedDate", "SortOrder"
FROM public."Policies"
ORDER BY "PolicyKey", "SortOrder", "EffectiveFromUtc" DESC;
