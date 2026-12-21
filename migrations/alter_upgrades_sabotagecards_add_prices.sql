-- เพิ่มคอลัมน์ราคาเหรียญ (Price) ให้ SabotageCards (ยังไม่มีคอลัมน์นี้อยู่แล้ว)
ALTER TABLE "SabotageCards" ADD COLUMN IF NOT EXISTS "Price" DECIMAL(20,4) DEFAULT 0;

-- เพิ่มคอลัมน์ราคาเพชร (DiamondPrice) ให้ Upgrades
ALTER TABLE "Upgrades" ADD COLUMN IF NOT EXISTS "DiamondPrice" DECIMAL(20,4) DEFAULT 0;

-- เพิ่มคอลัมน์ราคาเพชร (DiamondPrice) ให้ SabotageCards
ALTER TABLE "SabotageCards" ADD COLUMN IF NOT EXISTS "DiamondPrice" DECIMAL(20,4) DEFAULT 0;

-- ลบคอลัมน์ CoinPrice ที่ซ้ำซ้อนกับ Price เดิม (ถ้ามีอยู่แล้วจาก migration เก่า)
ALTER TABLE "Upgrades" DROP COLUMN IF EXISTS "CoinPrice";
ALTER TABLE "SabotageCards" DROP COLUMN IF EXISTS "CoinPrice";

-- Index สำหรับค้นกรองตามราคา
CREATE INDEX IF NOT EXISTS "IX_Upgrades_DiamondPrice" ON "Upgrades" ("DiamondPrice");
CREATE INDEX IF NOT EXISTS "IX_SabotageCards_DiamondPrice" ON "SabotageCards" ("DiamondPrice");
CREATE INDEX IF NOT EXISTS "IX_SabotageCards_Price" ON "SabotageCards" ("Price");

-- ลบ index เก่าของ CoinPrice (ถ้ามีอยู่แล้ว)
DROP INDEX IF EXISTS "IX_Upgrades_CoinPrice";
DROP INDEX IF EXISTS "IX_SabotageCards_CoinPrice";

COMMENT ON COLUMN "SabotageCards"."Price" IS 'ราคาซื้อการ์ดด้วยเหรียญ (COINS)';
COMMENT ON COLUMN "Upgrades"."DiamondPrice" IS 'ราคาอัปเกรดด้วยเพชร (DIAMONDS)';
COMMENT ON COLUMN "SabotageCards"."DiamondPrice" IS 'ราคาซื้อการ์ดด้วยเพชร (DIAMONDS)';
-- CoinPrice ถูกลบออกแล้ว ไม่มี comment อีกต่อไป
