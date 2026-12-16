-- ALTER Notifications: รองรับการส่งแบบกำหนดเวลา / แบ่งกลุ่มผู้เล่น จากหน้า Admin
-- รันซ้ำได้ปลอดภัย (idempotent)
--   ScheduledAtUtc : เวลาที่แจ้งเตือนจะเริ่มแสดง (NULL = แสดงทันที) — API จะซ่อนจนกว่าจะถึงเวลา
--   TargetAudience : กลุ่มเป้าหมายตอนส่ง ALL | GUEST | MEMBER (ข้อมูลประวัติแคมเปญ)
--   MinLevel/MaxLevel : ช่วงเลเวลเป้าหมายตอนส่ง (NULL = ไม่จำกัด)
--   CampaignId     : รหัสแคมเปญ ใช้จัดกลุ่มประวัติการส่ง/ยกเลิกแคมเปญที่ตั้งเวลาไว้

ALTER TABLE public."Notifications" ADD COLUMN IF NOT EXISTS "ScheduledAtUtc" timestamptz NULL;
ALTER TABLE public."Notifications" ADD COLUMN IF NOT EXISTS "TargetAudience" varchar(16) NULL;
ALTER TABLE public."Notifications" ADD COLUMN IF NOT EXISTS "MinLevel" int4 NULL;
ALTER TABLE public."Notifications" ADD COLUMN IF NOT EXISTS "MaxLevel" int4 NULL;
ALTER TABLE public."Notifications" ADD COLUMN IF NOT EXISTS "CampaignId" uuid NULL;

CREATE INDEX IF NOT EXISTS "IX_Notifications_CampaignId" ON public."Notifications" ("CampaignId") WHERE "CampaignId" IS NOT NULL;

-- Verify
SELECT "CampaignId", "TargetAudience", "MinLevel", "MaxLevel", "ScheduledAtUtc", COUNT(*) AS rows
FROM public."Notifications"
WHERE "CampaignId" IS NOT NULL
GROUP BY "CampaignId", "TargetAudience", "MinLevel", "MaxLevel", "ScheduledAtUtc"
ORDER BY MAX("CreatedDate") DESC
LIMIT 20;
