-- Seed master Cosmetics table with initial data
-- Run this AFTER create_cosmetics_master_table.sql

INSERT INTO public."Cosmetics" (
    "Code", "CreatedBy", "UpdatedBy", "Status",
    "CosmeticKey", "DisplayName", "Category", "CurrencyCode", "Price",
    "Description", "ImageUrl", "SortOrder", "IsLimited", "LimitedUntil"
) VALUES
-- SKINS (Character skins)
('COS001', NULL, NULL, 'PUBLISHED', 'skin_default', 'Default Somtum Chef', 'SKIN', 'COINS', 0, 'Default chef outfit', '/assets/images/cosmetics/skins/default.png', 1, false, NULL),
('COS002', NULL, NULL, 'PUBLISHED', 'skin_premium_1', 'Golden Chef', 'SKIN', 'COINS', 5000, 'Shiny golden chef outfit', '/assets/images/cosmetics/skins/golden.png', 2, false, NULL),
('COS003', NULL, NULL, 'PUBLISHED', 'skin_premium_2', 'Royal Chef', 'SKIN', 'DIAMONDS', 500, 'Elegant royal chef attire', '/assets/images/cosmetics/skins/royal.png', 3, false, NULL),
('COS004', NULL, NULL, 'PUBLISHED', 'skin_event_1', 'Festival Chef', 'SKIN', 'DIAMONDS', 800, 'Special festival outfit', '/assets/images/cosmetics/skins/festival.png', 4, true, '2026-02-15 23:59:59+00'),

-- FRAMES (Profile frames)
('COS005', NULL, NULL, 'PUBLISHED', 'frame_default', 'Basic Frame', 'FRAME', 'COINS', 0, 'Simple basic frame', '/assets/images/cosmetics/frames/basic.png', 10, false, NULL),
('COS006', NULL, NULL, 'PUBLISHED', 'frame_silver', 'Silver Frame', 'FRAME', 'COINS', 2000, 'Shiny silver frame', '/assets/images/cosmetics/frames/silver.png', 11, false, NULL),
('COS007', NULL, NULL, 'PUBLISHED', 'frame_gold', 'Gold Frame', 'FRAME', 'COINS', 10000, 'Premium gold frame', '/assets/images/cosmetics/frames/gold.png', 12, false, NULL),
('COS008', NULL, NULL, 'PUBLISHED', 'frame_diamond', 'Diamond Frame', 'FRAME', 'DIAMONDS', 1000, 'Exclusive diamond frame', '/assets/images/cosmetics/frames/diamond.png', 13, false, NULL),

-- EFFECTS (Visual effects)
('COS009', NULL, NULL, 'PUBLISHED', 'effect_sparkle', 'Sparkle Effect', 'EFFECT', 'COINS', 3000, 'Sparkling particles around character', '/assets/images/cosmetics/effects/sparkle.png', 20, false, NULL),
('COS010', NULL, NULL, 'PUBLISHED', 'effect_glow', 'Glow Effect', 'EFFECT', 'DIAMONDS', 600, 'Mystical glow aura', '/assets/images/cosmetics/effects/glow.png', 21, false, NULL),
('COS011', NULL, NULL, 'PUBLISHED', 'effect_fire', 'Fire Effect', 'EFFECT', 'DIAMONDS', 1200, 'Burning fire trail', '/assets/images/cosmetics/effects/fire.png', 22, true, '2026-03-31 23:59:59+00'),

-- ICONS (Profile icons)
('COS012', NULL, NULL, 'PUBLISHED', 'icon_chili', 'Chili Icon', 'ICON', 'COINS', 500, 'Cute chili pepper icon', '/assets/images/cosmetics/icons/chili.png', 30, false, NULL),
('COS013', NULL, NULL, 'PUBLISHED', 'icon_mortar', 'Mortar Icon', 'ICON', 'COINS', 500, 'Traditional mortar icon', '/assets/images/cosmetics/icons/mortar.png', 31, false, NULL),
('COS014', NULL, NULL, 'PUBLISHED', 'icon_crown', 'Crown Icon', 'ICON', 'DIAMONDS', 300, 'Royal crown icon', '/assets/images/cosmetics/icons/crown.png', 32, false, NULL),

-- TITLES (Display titles)
('COS015', NULL, NULL, 'PUBLISHED', 'title_novice', 'Novice Chef', 'TITLE', 'COINS', 0, 'Starting title for new chefs', '/assets/images/cosmetics/titles/novice.png', 40, false, NULL),
('COS016', NULL, NULL, 'PUBLISHED', 'title_expert', 'Expert Chef', 'TITLE', 'COINS', 5000, 'For experienced chefs', '/assets/images/cosmetics/titles/expert.png', 41, false, NULL),
('COS017', NULL, NULL, 'PUBLISHED', 'title_master', 'Master Chef', 'TITLE', 'DIAMONDS', 1000, 'Elite master chef title', '/assets/images/cosmetics/titles/master.png', 42, false, NULL),
('COS018', NULL, NULL, 'PUBLISHED', 'title_legend', 'Legendary Chef', 'TITLE', 'DIAMONDS', 5000, 'Legendary status', '/assets/images/cosmetics/titles/legend.png', 43, true, '2026-12-31 23:59:59+00')

ON CONFLICT ("CosmeticKey") DO UPDATE SET
    "DisplayName" = EXCLUDED."DisplayName",
    "Category" = EXCLUDED."Category",
    "CurrencyCode" = EXCLUDED."CurrencyCode",
    "Price" = EXCLUDED."Price",
    "Description" = EXCLUDED."Description",
    "ImageUrl" = EXCLUDED."ImageUrl",
    "SortOrder" = EXCLUDED."SortOrder",
    "IsLimited" = EXCLUDED."IsLimited",
    "LimitedUntil" = EXCLUDED."LimitedUntil",
    "UpdatedDate" = CURRENT_TIMESTAMP,
    "Status" = EXCLUDED."Status";