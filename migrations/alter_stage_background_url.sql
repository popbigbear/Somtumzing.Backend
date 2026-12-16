-- ============================================================================
-- ALTER: เพิ่มคอลัมน์ BackgroundUrl ให้ตาราง Stages (พื้นหลังประจำด่าน)
-- รันบน production DB ได้ปลอดภัย: รันซ้ำได้ (idempotent)
-- ค่า BackgroundUrl คือ path ใต้ frontend public/  (public/assets/background/<file>)
-- ไฟล์ปลายทางต้องมีอยู่จริงในโฟลเดอร์ public/assets/background ของ frontend
-- ============================================================================

-- 1. เพิ่มคอลัมน์ (ถ้ายังไม่มี)
ALTER TABLE "Stages" ADD COLUMN IF NOT EXISTS "BackgroundUrl" text;

-- 2. กำหนดพื้นหลังประจำแต่ละด่านตามธีมไฟล์ใน public/assets/background
UPDATE "Stages" SET "BackgroundUrl" = '/assets/background/bg-run-road.jpg',        "UpdatedDate" = NOW() WHERE "StageKey" = 'market_novice';  -- ตลาดนัดมือใหม่ (ริมถนน)
UPDATE "Stages" SET "BackgroundUrl" = '/assets/background/bg-run-nightmarket.jpg', "UpdatedDate" = NOW() WHERE "StageKey" = 'night_market';   -- ตลาดกลางคืน
UPDATE "Stages" SET "BackgroundUrl" = '/assets/background/bg-run-morlam.jpg',       "UpdatedDate" = NOW() WHERE "StageKey" = 'festival_plaza'; -- สนามเทศกาล (เวทีหมอลำงานวัด)
UPDATE "Stages" SET "BackgroundUrl" = '/assets/background/bg-run-soi.jpg',          "UpdatedDate" = NOW() WHERE "StageKey" = 'tourist_zone';   -- เขตท่องเที่ยว (ปากซอย)
UPDATE "Stages" SET "BackgroundUrl" = '/assets/background/bg-run-football.jpg',     "UpdatedDate" = NOW() WHERE "StageKey" = 'vip_district';   -- เขต VIP (สนามฟุตบอล)

-- 3. เปลี่ยนพื้นหลังด่านใดด่านหนึ่งภายหลัง: แก้เฉพาะแถว StageKey นั้นด้วย UPDATE ด้านบน
--    (ห้ามใช้ไฟล์ "bg-run-soi (2).jpg" เพราะมีวงเล็บ/เว้นวรรคในชื่อไฟล์)

-- ============================================================================
-- Verify
-- ============================================================================
SELECT "StageKey", "DisplayName", "BackgroundUrl", "SortOrder", "RequiredUnlockStars", "Status"
FROM "Stages"
ORDER BY "SortOrder";
