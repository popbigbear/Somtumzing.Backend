-- Add ImageUrl column to SabotageCards table
-- Run this on production database

ALTER TABLE "SabotageCards" 
ADD COLUMN IF NOT EXISTS "ImageUrl" VARCHAR(500);

COMMENT ON COLUMN "SabotageCards"."ImageUrl" IS 'URL to card image asset';

-- Update existing cards with default images based on Kind
UPDATE "SabotageCards" 
SET "ImageUrl" = CASE 
    WHEN "Kind" = 'distraction' THEN '/assets/images/modifiers/fly_swarm.png'
    WHEN "Kind" = 'environment' THEN '/assets/images/modifiers/environment.png'
    WHEN "Kind" = 'resource' THEN '/assets/images/modifiers/resource.png'
    WHEN "Kind" = 'customer' THEN '/assets/images/modifiers/customer.png'
    WHEN "Kind" = 'penalty' THEN '/assets/images/modifiers/penalty.png'
    WHEN "Kind" = 'direct' THEN '/assets/images/modifiers/direct.png'
    WHEN "Kind" = 'equipment' THEN '/assets/images/modifiers/equipment.png'
    WHEN "Kind" = 'logistics' THEN '/assets/images/modifiers/logistics.png'
    ELSE '/assets/images/modifiers/default.png'
END
WHERE "ImageUrl" IS NULL;