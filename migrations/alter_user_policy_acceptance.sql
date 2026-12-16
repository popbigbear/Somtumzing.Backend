-- ALTER Users: เก็บประวัติการยอมรับนโยบายของผู้เล่น (ใช้ร่วมกับ POST /api/v1/auth/accept-policy)
-- รันซ้ำได้ปลอดภัย (idempotent)
--   PolicyAcceptedAt : เวลาที่ผู้เล่นกดยอมรับนโยบายล่าสุด (NULL = ยังไม่เคยยอมรับ)
--   PolicyVersion    : เวอร์ชันนโยบายที่ยอมรับล่าสุด
--   DeviceId         : อุปกรณ์ล่าสุดของผู้เล่น (ถ้าส่งมากับคำขอยอมรับนโยบาย)

ALTER TABLE public."Users" ADD COLUMN IF NOT EXISTS "PolicyAcceptedAt" timestamptz NULL;
ALTER TABLE public."Users" ADD COLUMN IF NOT EXISTS "PolicyVersion" varchar(32) NULL;
ALTER TABLE public."Users" ADD COLUMN IF NOT EXISTS "DeviceId" text NULL;

-- Verify
SELECT "UserName", "PolicyVersion", "PolicyAcceptedAt", "DeviceId"
FROM public."Users"
WHERE "PolicyAcceptedAt" IS NOT NULL
ORDER BY "PolicyAcceptedAt" DESC
LIMIT 20;
