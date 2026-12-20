-- เพิ่มคอลัมน์ราคาแยกสกุลเงินในตาราง Upgrades (Coin + Diamond)
ALTER TABLE "Upgrades" ADD COLUMN IF NOT EXISTS "CoinPrice" DECIMAL(20,4) DEFAULT 0;
ALTER TABLE "Upgrades" ADD COLUMN IF NOT EXISTS "DiamondPrice" DECIMAL(20,4) DEFAULT 0;

-- เพิ่มคอลัมน์ราคาแยกสกุลเงินในตาราง SabotageCards (Coin + Diamond)
ALTER TABLE "SabotageCards" ADD COLUMN IF NOT EXISTS "CoinPrice" DECIMAL(20,4) DEFAULT 0;
ALTER TABLE "SabotageCards" ADD COLUMN IF NOT EXISTS "DiamondPrice" DECIMAL(20,4) DEFAULT 0;

-- Index สำหรับค้นกรองตามราคา
CREATE INDEX IF NOT EXISTS "IX_Upgrades_CoinPrice" ON "Upgrades" ("CoinPrice");
CREATE INDEX IF NOT EXISTS "IX_Upgrades_DiamondPrice" ON "Upgrades" ("DiamondPrice");
CREATE INDEX IF NOT EXISTS "IX_SabotageCards_CoinPrice" ON "SabotageCards" ("CoinPrice");
CREATE INDEX IF NOT EXISTS "IX_SabotageCards_DiamondPrice" ON "SabotageCards" ("DiamondPrice");

COMMENT ON COLUMN "Upgrades"."CoinPrice" IS 'ราคาอัปเกรดด้วยเหรียญ (COINS)';
COMMENT ON COLUMN "Upgrades"."DiamondPrice" IS 'ราคาอัปเกรดด้วยเพชร (DIAMONDS)';
COMMENT ON COLUMN "SabotageCards"."CoinPrice" IS 'ราคาซื้อการ์ดด้วยเหรียญ (COINS)';
COMMENT ON COLUMN "SabotageCards"."DiamondPrice" IS 'ราคาซื้อการ์ดด้วยเพชร (DIAMONDS)';
