-- Migration: Add missing columns to GameConfigs table
-- Generated: 2026-11-28 (based on actual table DDL)

-- Add new columns to GameConfigs table that don't exist yet
ALTER TABLE "GameConfigs" 
ADD COLUMN IF NOT EXISTS "DiceWinCoins" INT4 DEFAULT 25,
ADD COLUMN IF NOT EXISTS "DiceLossCoins" INT4 DEFAULT -10,
ADD COLUMN IF NOT EXISTS "DiceWinPowerCard" BOOLEAN DEFAULT TRUE,
ADD COLUMN IF NOT EXISTS "SpeedCardDurationSec" INT4 DEFAULT 12,
ADD COLUMN IF NOT EXISTS "SpeedCardBonusCoins" INT4 DEFAULT 10,
ADD COLUMN IF NOT EXISTS "DeliveryTipCoins" INT4 DEFAULT 15,
ADD COLUMN IF NOT EXISTS "FleeImmunitySec" INT4 DEFAULT 6,
ADD COLUMN IF NOT EXISTS "QueueCapacity" INT4 DEFAULT 5,
ADD COLUMN IF NOT EXISTS "UrgentThreshold" INT4 DEFAULT 4,
ADD COLUMN IF NOT EXISTS "WarningTimeSec" INT4 DEFAULT 10,
ADD COLUMN IF NOT EXISTS "UrgentSlotBase" INT4 DEFAULT 1,
ADD COLUMN IF NOT EXISTS "UrgentSlotIntervalSec" INT4 DEFAULT 10,
ADD COLUMN IF NOT EXISTS "TablesJson" TEXT DEFAULT '[]',
ADD COLUMN IF NOT EXISTS "DiceRoundsJson" TEXT DEFAULT '[]';

-- Update existing records with default values
UPDATE "GameConfigs" 
SET 
    "DiceWinCoins" = COALESCE("DiceWinCoins", 25),
    "DiceLossCoins" = COALESCE("DiceLossCoins", -10),
    "DiceWinPowerCard" = COALESCE("DiceWinPowerCard", TRUE),
    "SpeedCardDurationSec" = COALESCE("SpeedCardDurationSec", 12),
    "SpeedCardBonusCoins" = COALESCE("SpeedCardBonusCoins", 10),
    "DeliveryTipCoins" = COALESCE("DeliveryTipCoins", 15),
    "FleeImmunitySec" = COALESCE("FleeImmunitySec", 6),
    "QueueCapacity" = COALESCE("QueueCapacity", 5),
    "UrgentThreshold" = COALESCE("UrgentThreshold", 4),
    "WarningTimeSec" = COALESCE("WarningTimeSec", 10),
    "UrgentSlotBase" = COALESCE("UrgentSlotBase", 1),
    "UrgentSlotIntervalSec" = COALESCE("UrgentSlotIntervalSec", 10),
    "TablesJson" = COALESCE("TablesJson", '[]'),
    "DiceRoundsJson" = COALESCE("DiceRoundsJson", '[]');

-- Update TablesJson with default tables if empty
UPDATE "GameConfigs" 
SET "TablesJson" = '[
  {"id": 1, "label": "โต๊ะ 1", "customer": "ป้าแดง", "status": "urgent", "orders": 1},
  {"id": 2, "label": "โต๊ะ 2", "customer": "พี่วินหน้าซอย", "status": "waiting", "orders": 2},
  {"id": 3, "label": "โต๊ะ 3", "customer": "น้องออฟฟิศ", "status": "waiting", "orders": 1},
  {"id": 4, "label": "โต๊ะ 4", "customer": "เจ๊ขายหวย", "status": "waiting", "orders": 3}
]'::jsonb
WHERE "TablesJson" = '[]' OR "TablesJson" IS NULL;

-- Update DiceRoundsJson with default dice rounds if empty
UPDATE "GameConfigs" 
SET "DiceRoundsJson" = '[
  {"label": "เช้า", "choice": null, "dice": [], "total": null, "delta": null},
  {"label": "กลางวัน", "choice": null, "dice": [], "total": null, "delta": null},
  {"label": "เย็น", "choice": null, "dice": [], "total": null, "delta": null}
]'::jsonb
WHERE "DiceRoundsJson" = '[]' OR "DiceRoundsJson" IS NULL;

-- Rollback (if needed)
-- ALTER TABLE "GameConfigs" 
-- DROP COLUMN IF EXISTS "DiceWinCoins",
-- DROP COLUMN IF EXISTS "DiceLossCoins",
-- DROP COLUMN IF EXISTS "DiceWinPowerCard",
-- DROP COLUMN IF EXISTS "SpeedCardDurationSec",
-- DROP COLUMN IF EXISTS "SpeedCardBonusCoins",
-- DROP COLUMN IF EXISTS "DeliveryTipCoins",
-- DROP COLUMN IF EXISTS "FleeImmunitySec",
-- DROP COLUMN IF EXISTS "QueueCapacity",
-- DROP COLUMN IF EXISTS "UrgentThreshold",
-- DROP COLUMN IF EXISTS "WarningTimeSec",
-- DROP COLUMN IF EXISTS "UrgentSlotBase",
-- DROP COLUMN IF EXISTS "UrgentSlotIntervalSec",
-- DROP COLUMN IF EXISTS "TablesJson",
-- DROP COLUMN IF EXISTS "DiceRoundsJson";