-- Seed sample PlayerIngredients data for testing
-- Run this AFTER seed_ingredients.sql and after creating a test player
-- This populates starting inventory for a player

-- ============================================
-- Sample PlayerIngredients for a test player
-- Replace 'REPLACE_WITH_PLAYER_UUID' with actual User.Id from AspNetUsers or Users table
-- ============================================

-- First, let's create a helper to get a test player ID (first active user)
-- In production, you would run this for each player during onboarding

-- Option 1: For a specific known player (replace the UUID)
-- INSERT INTO public."PlayerIngredients" ("PlayerPK", "ItemKey", "Quantity", "Code", "Status", "CreatedDate", "UpdatedDate")
-- SELECT u."Id", i."ItemKey", 
--     CASE i."ItemKey"
--         WHEN 'chili' THEN 50
--         WHEN 'lime' THEN 50
--         WHEN 'fish' THEN 30
--         WHEN 'sugar' THEN 50
--         WHEN 'fermented' THEN 40
--         WHEN 'tomato' THEN 0
--         WHEN 'longbean' THEN 0
--         WHEN 'peanut' THEN 0
--         WHEN 'dried_shrimp' THEN 0
--         WHEN 'palm_sugar' THEN 0
--         WHEN 'bird_chili' THEN 0
--         WHEN 'krabi_lime' THEN 0
--         WHEN 'golden_fish' THEN 0
--         ELSE 0
--     END,
--     'PING_' || i."ItemKey", 'ACTIVE', CURRENT_TIMESTAMP, CURRENT_TIMESTAMP
-- FROM public."Users" u
-- CROSS JOIN public."Ingredients" i
-- WHERE u."Id" = 'REPLACE_WITH_PLAYER_UUID'::uuid
--   AND i."Status" = 'ACTIVE'
-- ON CONFLICT ("PlayerPK", "ItemKey") DO UPDATE SET
--     "Quantity" = EXCLUDED."Quantity",
--     "UpdatedDate" = CURRENT_TIMESTAMP;

-- Option 2: Auto-populate for ALL existing players who don't have ingredients yet
-- Run this once to initialize all existing players
INSERT INTO public."PlayerIngredients" ("PlayerPK", "ItemKey", "Quantity", "Code", "Status", "CreatedDate", "UpdatedDate")
SELECT u."Id", i."ItemKey", 
    CASE i."ItemKey"
        WHEN 'chili' THEN 50
        WHEN 'lime' THEN 50
        WHEN 'fish' THEN 30
        WHEN 'sugar' THEN 50
        WHEN 'fermented' THEN 40
        ELSE 0
    END,
    'PING_' || u."Id" || '_' || i."ItemKey", 'ACTIVE', CURRENT_TIMESTAMP, CURRENT_TIMESTAMP
FROM public."Users" u
CROSS JOIN public."Ingredients" i
WHERE u."IsSuspended" = false
  AND i."Status" = 'ACTIVE'
  AND i."Category" = 'basic'  -- Only basic ingredients at start
  AND NOT EXISTS (
      SELECT 1 FROM public."PlayerIngredients" pi 
      WHERE pi."PlayerPK" = u."Id" AND pi."ItemKey" = i."ItemKey"
  );

-- Verify the data
SELECT u."Email", pi."ItemKey", pi."Quantity", i."DisplayName", i."Category"
FROM public."PlayerIngredients" pi
JOIN public."Users" u ON u."Id" = pi."PlayerPK"
JOIN public."Ingredients" i ON i."ItemKey" = pi."ItemKey"
WHERE u."IsSuspended" = false
ORDER BY u."Email", i."SortOrder";