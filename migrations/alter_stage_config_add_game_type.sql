ALTER TABLE "StageConfigs"
  ADD COLUMN IF NOT EXISTS "GameType" integer NOT NULL DEFAULT 1;

CREATE INDEX IF NOT EXISTS "IX_StageConfigs_GameType"
  ON "StageConfigs" ("GameType");

COMMENT ON COLUMN "StageConfigs"."GameType" IS 'ประเภทเกมในด่านนั้น ๆ (เช่น 1 = โหมดปกติ)';
