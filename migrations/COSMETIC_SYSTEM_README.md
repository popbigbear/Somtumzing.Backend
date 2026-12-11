-- Summary of Cosmetic System Migration Scripts
-- Run in this order:
-- 1. create_cosmetics_master_table.sql
-- 2. seed_cosmetics.sql
-- 3. migrate_playercosmetics_cosmeticpk.sql

-- For purchasing cosmetics, the following API endpoints need to be added:
-- GET /api/v1/shop/cosmetics - List all available cosmetics with prices (from master Cosmetics table)
-- POST /api/v1/shop/cosmetics/{cosmeticKey}/purchase - Purchase a cosmetic
-- POST /api/v1/collection/{cosmeticKey}/equip - Equip a cosmetic (already exists)

-- The purchase logic should:
-- 1. Look up cosmetic from master Cosmetics table by CosmeticKey
-- 2. Check if player already owns it (PlayerCosmetics.Unlocked = true)
-- 3. Check currency (Coins or Diamonds based on CurrencyCode)
-- 4. Deduct currency
-- 5. Create or update PlayerCosmetics record with Unlocked = true
-- 6. Record WalletTransaction