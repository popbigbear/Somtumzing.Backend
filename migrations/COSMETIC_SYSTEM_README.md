-- Summary of Cosmetic System Migration Scripts
-- Run in this order:
-- 1. create_cosmetics_master_table.sql
-- 2. seed_cosmetics.sql
-- 3. migrate_playercosmetics_cosmeticpk.sql

-- API endpoints (implemented in GameController.cs — ต้องรัน SQL 3 ไฟล์ด้านบนบน DB ก่อน endpoint ใช้งานได้จริง):
-- GET /api/v1/shop/cosmetics - รายการ master Cosmetics (PUBLISHED, เรียง SortOrder) พร้อม owned/equipped/isAvailable + ยอด Coins/Diamonds
-- POST /api/v1/shop/cosmetics/{cosmeticKey}/purchase - ซื้อตาม CurrencyCode ของ master
-- POST /api/v1/collection/{cosmeticKey}/equip - Equip a cosmetic (already exists)

-- The purchase logic should:
-- 1. Look up cosmetic from master Cosmetics table by CosmeticKey
-- 2. Check if player already owns it (PlayerCosmetics.Unlocked = true)
-- 3. Check currency (Coins or Diamonds based on CurrencyCode)
-- 4. Deduct currency
-- 5. Create or update PlayerCosmetics record with Unlocked = true
-- 6. Record WalletTransaction (เฉพาะสกุล COINS ผ่าน SyncWalletBalanceAsync; DIAMONDS หักยอด Diamonds โดยตรงตาม pattern ของ refill)
-- Errors: ไม่พบ cosmetic (404), หมดเวลาจำหน่าย limited (409), มีอยู่แล้ว/ALREADY_OWNED (409), เหรียญ/เพชรไม่พอ (409)