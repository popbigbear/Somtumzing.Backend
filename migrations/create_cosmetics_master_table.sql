-- Create master Cosmetics table with pricing
-- Run this BEFORE migrate_playercosmetics_cosmeticpk.sql

-- 1. Create master Cosmetics table (similar to Upgrades table)
CREATE TABLE IF NOT EXISTS public."Cosmetics" (
    "PK" uuid NOT NULL DEFAULT gen_random_uuid(),
    "Code" varchar(40) NOT NULL,
    "CreatedDate" timestamptz NOT NULL DEFAULT CURRENT_TIMESTAMP,
    "CreatedBy" uuid NULL,
    "UpdatedDate" timestamptz NOT NULL DEFAULT CURRENT_TIMESTAMP,
    "UpdatedBy" uuid NULL,
    "Status" varchar(24) NOT NULL DEFAULT 'PUBLISHED'::character varying,
    "CosmeticKey" varchar(64) NOT NULL,
    "DisplayName" varchar(160) NOT NULL,
    "Category" varchar(32) NOT NULL DEFAULT 'SKIN'::character varying, -- SKIN, FRAME, EFFECT, ICON, TITLE
    "CurrencyCode" varchar(32) NOT NULL DEFAULT 'COINS'::character varying, -- COINS, DIAMONDS
    "Price" numeric(20,4) NOT NULL DEFAULT 0,
    "Description" varchar(256) NULL,
    "ImageUrl" text NULL,
    "SortOrder" int4 NOT NULL DEFAULT 0,
    "IsLimited" bool NOT NULL DEFAULT false,
    "LimitedUntil" timestamptz NULL,
    CONSTRAINT "CK_Cosmetics_Status" CHECK (("Status")::text = ANY ((ARRAY['PUBLISHED'::character varying, 'DRAFT'::character varying, 'ARCHIVED'::character varying])::text[])),
    CONSTRAINT "CK_Cosmetics_CurrencyCode" CHECK (("CurrencyCode")::text = ANY ((ARRAY['COINS'::character varying, 'DIAMONDS'::character varying])::text[])),
    CONSTRAINT "CK_Cosmetics_Category" CHECK (("Category")::text = ANY ((ARRAY['SKIN'::character varying, 'FRAME'::character varying, 'EFFECT'::character varying, 'ICON'::character varying, 'TITLE'::character varying])::text[])),
    CONSTRAINT "PK_Cosmetics" PRIMARY KEY ("PK"),
    CONSTRAINT "FK_Cosmetics_Users_CreatedBy" FOREIGN KEY ("CreatedBy") REFERENCES public."Users"("Id") ON DELETE RESTRICT,
    CONSTRAINT "FK_Cosmetics_Users_UpdatedBy" FOREIGN KEY ("UpdatedBy") REFERENCES public."Users"("Id") ON DELETE RESTRICT
);

CREATE UNIQUE INDEX IF NOT EXISTS "IX_Cosmetics_Code" ON public."Cosmetics" ("Code");
CREATE UNIQUE INDEX IF NOT EXISTS "IX_Cosmetics_CosmeticKey" ON public."Cosmetics" ("CosmeticKey");
CREATE INDEX IF NOT EXISTS "IX_Cosmetics_CreatedBy" ON public."Cosmetics" ("CreatedBy");
CREATE INDEX IF NOT EXISTS "IX_Cosmetics_UpdatedBy" ON public."Cosmetics" ("UpdatedBy");
CREATE INDEX IF NOT EXISTS "IX_Cosmetics_ImageUrl" ON public."Cosmetics" ("ImageUrl") WHERE "ImageUrl" IS NOT NULL;
CREATE INDEX IF NOT EXISTS "IX_Cosmetics_Category" ON public."Cosmetics" ("Category");
CREATE INDEX IF NOT EXISTS "IX_Cosmetics_Status" ON public."Cosmetics" ("Status");