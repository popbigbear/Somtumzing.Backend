# Seed Data Scripts Summary

## Run Order for Production Deployment

### 1. Core Tables (already exist)
- `create_ingredients_table.sql` - Creates Ingredients master table
- `fix_production_migration.sql` - Fixes production migration issues
- `create_cosmetics_master_table.sql` - Creates Cosmetics master table (NEW)

### 2. Master Data (Reference Tables)
```bash
# Run in this order:
1. seed_ingredients.sql           # 13 ingredients (5 basic, 5 premium, 3 special)
2. seed_upgrades.sql              # 22 upgrades across 5 categories (NEW)
3. seed_cosmetics.sql             # 18 cosmetics across 5 categories (NEW)
4. seed_chaos_events.sql          # 8 chaos events
5. seed_stages.sql                # 5 stages with configs
6. seed_sabotage_cards.sql        # 20+ sabotage cards
7. seed_achievements_missions.sql # 20 achievements, 15 missions
```

### 3. Player Data Initialization (Run AFTER master data and player registration)
```bash
# Run for existing players:
8. seed_player_ingredients.sql    # Starting inventory for all players (basic ingredients)
9. seed_player_upgrades.sql       # Starting upgrades for all players (level 1 basics)
10. migrate_playercosmetics_cosmeticpk.sql  # Link existing PlayerCosmetics to master
```

### 4. Schema Fixes (if needed)
- `migrate_playeringredients_ingredientpk.sql` - Populate IngredientPK from ItemKey
- `fix_playeringredients_fk.sql` - Fix FK shadow property issue
- `add_sabotage_card_imageurl.sql` - Add ImageUrl to SabotageCards
- `add_energy_recovery_column.sql` - Add LastEnergyRecoveryAt to Users

---

## Upgrade Pricing Formula

The upgrade cost calculation follows this formula (implemented in `GameController.cs:1030` and `ShopController.cs:80`):

```
Cost = BasePrice × (CurrentLevel + 1)
```

### Example: mortar_level_1 (BasePrice = 100 COINS)
| Current Level | Cost to Next Level | Formula |
|---------------|-------------------|---------|
| 0 → 1 | 100 | 100 × (0 + 1) |
| 1 → 2 | 200 | 100 × (1 + 1) |
| 2 → 3 | 300 | 100 × (2 + 1) |
| 3 → 4 | 400 | 100 × (3 + 1) |
| 4 → 5 | 500 | 100 × (4 + 1) |

### Categories in seed_upgrades.sql:
| Category | Upgrades | Currency | Max Level |
|----------|----------|----------|-----------|
| MORTAR | 5 | COINS/DIAMONDS | 5 |
| STOVE | 5 | COINS/DIAMONDS | 5 |
| TABLE | 3 | COINS/DIAMONDS | 3 |
| INGREDIENT | 5 | COINS/DIAMONDS | 5/3 |
| SPECIAL | 4 | DIAMONDS | 1/3 |

---

## Starting Inventory (seed_player_ingredients.sql)

Basic ingredients given to all new/existing players:
| ItemKey | DisplayName | Starting Quantity | BaseMaxQuantity |
|---------|-------------|-------------------|-----------------|
| chili | พริกขี้หนู | 50 | 50 |
| lime | มะนาว | 50 | 50 |
| fish | น้ำปลา | 30 | 30 |
| sugar | น้ำตาลปี๊บ | 50 | 50 |
| fermented | ก้อนข้าวหมัก | 40 | 40 |

Premium & Special ingredients start at 0 (must purchase/upgrade to unlock).

---

## Starting Upgrades (seed_player_upgrades.sql)

Level 1 on first upgrade of each core category:
| UpgradeKey | DisplayName | Category | Level |
|------------|-------------|----------|-------|
| mortar_level_1 | ครกไม้พื้นฐาน | MORTAR | 1 |
| stove_level_1 | เตาถ่านพื้นฐาน | STOVE | 1 |
| table_level_1 | โต๊ะไม้เดี่ยว | TABLE | 1 |
| ingredient_storage_1 | ตู้เย็นเล็ก | INGREDIENT | 1 |

---

## Cosmetic Pricing (seed_cosmetics.sql)

| Category | Currency | Price Range |
|----------|----------|-------------|
| SKIN | COINS/DIAMONDS | 0 - 5000 COINS / 500 - 800 DIAMONDS |
| FRAME | COINS/DIAMONDS | 0 - 10000 COINS / 1000 DIAMONDS |
| EFFECT | COINS/DIAMONDS | 3000 COINS / 600 - 1200 DIAMONDS |
| ICON | COINS/DIAMONDS | 500 COINS / 300 DIAMONDS |
| TITLE | COINS/DIAMONDS | 0 - 5000 COINS / 1000 - 5000 DIAMONDS |

Limited-time items have `IsLimited = true` and `LimitedUntil` timestamp.