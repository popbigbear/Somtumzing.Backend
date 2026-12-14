# Player Attributes Design — รถเข็น & ตัวละคร

> สถานะ: **implement แล้ว** — SQL scripts + entity/DbContext + `GET /api/v1/attributes`, effective attributes ใน StartRun response, `POST /runs/{runId}/cards/{cardKey}/play`, `POST /attributes/{key}/levelup` (GameController)
> ไฟล์ SQL: `migrations/create_player_attributes.sql` → `migrations/seed_attributes.sql` → `migrations/seed_card_attribute_mods.sql`
> หมายเหตุ v2: PlayCard หัก Energy แล้ว — cost = `ceil(EnergyCostPct × MaxEnergy)` (MaxEnergy=10), ไม่พอคืน `409 Insufficient Energy` โดยไม่บันทึกอะไร; การ์ดใบเดิม (Kind ไม่ใช่ `counter`) เล่นซ้ำในรันเดียวกันไม่ได้แม้ effect หมดอายุ (`409 Card Already Used`, เช็คจาก instance `ACTIVE` ตัวใดก็ตาม) — "instance หมดอายุ ≠ การ์ดคืนมือ"; การ์ด `counter` เล่นซ้ำได้และลบ debuff ที่มัน counter (`REMOVED`); Chaos trigger สร้าง debuff instance อัตโนมัติจาก `sabotageCardKey` ใน `ChaosEventDefinition.ActiveEffects` (ไม่เสีย Energy, retrigger หลังหมดอายุ/REMOVED ได้, กัน stack ใบเดียวกันที่ยัง active+ไม่หมดอายุ), ตอบ chaos สำเร็จ = ลบ debuff ที่ผูกกันทันที (ดูตาราง mapping ข้อ 4.1)

## 1. แนวคิดหลัก

Attribute เป็น **stat layer กลาง** ของผู้เล่น แบ่ง 2 กลุ่ม ใช้ค่าฐานเป็นเปอร์เซ็นต์ (100 = ปกติ) เพื่อให้การ์ดบวก/ลบแบบ % เข้าใจง่าย และมี `tip_chance` ที่เป็นค่าแต้มเปอร์เซ็นต์โดยตรง (ฐาน 5%)

Attribute มาจาก 3 แหล่งที่ซ้อนกันระหว่างเล่น:

| แหล่ง | อยู่ได้นาน | ตัวอย่าง |
|-------|-----------|----------|
| **Base** (จาก master `Attributes`) | ถาวร | `cooking_speed` ฐาน 100 |
| **Level ของผู้เล่น** (`PlayerAttributes.Level`) | ถาวร | เลเวล 10 → 100 + 9×2 = 118 |
| **การ์ดระหว่าง RUN** (`SabotageCardAttributeMods` + `RunCardInstances`) | เฉพาะรัน/ตาม_duration ของการ์ด | การ์ดเทอร์โบรถเข็น → `cart_speed` +25% |

PlayerUpgrades เดิม (MORTAR/STOVE/TABLE/INGREDIENT/SPECIAL) ยังอยู่และทำงานเหมือนเดิม — Attribute เป็นเลเยอร์แยกที่การ์ดมาบวกได้ อนาคต upgrade สามารถให้ BonusValue ของ attribute ได้โดยไม่ต้องรื้อระบบเก่า

## 2. Attribute ทั้ง 12 ตัว

### 2.1 กลุ่มรถเข็น (CART) — "ร้านเคลื่อนที่"

| AttributeKey | ชื่อไทย | ผลต่อเกม | ฐาน | เติบโต/เลเวล |
|--------------|---------|----------|-----|--------------|
| `cart_speed` | ความเร็วรถเข็น | เข็นเร็วขึ้น หลบเทศกิจ/เจ้าหน้าที่พ้นง่าย ย้ายที่ไว | 100% | +2 |
| `customer_attraction` | ดึงดูดลูกค้า | ลูกค้าเข้าร้านถี่ขึ้น ลดเวลารอออเดอร์แรก | 100% | +2 |
| `queue_endurance` | ความทนคิว | ลูกค้ารอได้นานขึ้นก่อนหงุดหงิด (patience +) | 100% | +2 |
| `inspection_evasion` | หลบการตรวจ | เจ้าหน้าที่มาตรวจถี่น้อยลง / ผ่านการตรวจง่ายขึ้น | 100% | +1 |
| `cart_capacity` | ความจุรถเข็น | บรรทุกวัตถุดิบได้มากขึ้น (max quantity +) | 100% | +3 |
| `road_presence` | ความโดดเด่นหน้าร้าน | โอกาสลูกค้า VIP/เซเลบแวะ + ทิปหนักขึ้น | 100% | +2 |

### 2.2 กลุ่มตัวละคร (PLAYER) — "ฝีมือพ่อค้าแม่ค้า"

| AttributeKey | ชื่อไทย | ผลต่อเกม | ฐาน | เติบโต/เลเวล |
|--------------|---------|----------|-----|--------------|
| `cooking_speed` | ความเร็วทำอาหาร | ทุกขั้นตอนปรุงเสร็จเร็วขึ้น | 100% | +2 |
| `pounding_speed` | ความเร็วตำ | ลดเวลารอการตำต่อจาน | 100% | +3 |
| `taste_quality` | ความอร่อย/ฝีมือ | รีวิวดีขึ้น คะแนนอร่อยสูงขึ้น มีผลต่อดาว/ยอดขาย | 100% | +2 |
| `tip_chance` | โอกาสได้ทิป | % ที่ลูกค้าจะให้ทิปเพิ่มต่อออเดอร์ | 5% | +0.5 |
| `charm` | เสน่ห์/วาทศิลป์ | ลูกค้าใจเย็นลง ลดคอมเพลน โอกาสรีวิวบวก | 100% | +2 |
| `stamina` | ความอึด | เหนื่อยช้าลง ฟื้น Energy ระหว่างวันเร็วขึ้น | 100% | +2 |

## 3. สูตรคำนวณ (stacking)

```
PermanentValue(attr) = BaseValue + (PlayerLevel - 1) × GrowthPerLevel

EffectiveValue(attr) = clamp(
    PermanentValue × (1 + ΣPercentMods / 100) + ΣFlatMods,
    MinValue, MaxValue )
```

- **PERCENT mod**: บวกเป็น % ของ PermanentValue (การ์ด +25% บนฐาน 118 → +29.5)
- **FLAT mod**: บวก/ลบค่าโดยตรง (การ์ดทิป +3 → +3 แต้ม) — ใช้กับ `tip_chance` เป็นหลัก
- การ์ดลบ (sabotage) ใช้ค่าติดลบเช่นเดียวกัน (-30%)
- หมดอายุการ์ด = `PlayedAt + EffectDurationSeconds` จากตัวการ์ด (`SabotageCard.EffectDurationSeconds`, 0 = ทั้งรันถือว่าไม่หมดในรันสั้น ๆ ให้ใช้ duration ของการ์ดตรง ๆ)

## 4. การผสานกับ Card ระหว่าง RUN

```
StartRun ──► response มี effectiveAttributes (permanent ล้วน ยังไม่มีการ์ด)
   │
   ├─► ผู้เล่นกดใช้การ์ด (เช่น "เทอร์โบติดล้อรถเข็น")
   │     POST /runs/{runId}/cards/{cardKey}/play
   │       ├─ เช็คการ์ดซ้ำในรัน (ไม่ใช่ counter) → 409 Card Already Used
   │       ├─ เช็ค/หัก Energy = ceil(EnergyCostPct × 10) → ไม่พอ 409 Insufficient Energy
   │       ├─ บันทึก RunCardInstances (+ EffectSnapshot ของ mods ณ เวลาที่เล่น)
   │       └─ คำนวณ EffectiveValue ใหม่ทุกตัว → คืนให้ frontend ทันที (+ EnergyCost, RemainingEnergy)
   │
   ├─► Chaos trigger → ถ้า definition มี sabotageCardKey ให้สร้าง debuff RunCardInstance อัตโนมัติ
   │     (ไม่หัก Energy, ExpiresAt = now + EffectDurationSeconds ของการ์ด ไม่ใช่ ResponseWindow,
   │      retrigger ซ้ำได้หลังหมดอายุ/REMOVED แต่ไม่ stack ใบเดียวกันที่ยัง ACTIVE+ไม่หมดอายุ)
   │     ตอบ chaos สำเร็จ (POST /chaos-events/{id}/respond) → instance ที่ผูกกันเป็น REMOVED ทันที
   │     การ์ด counter เล่นผ่าน PlayCard → ล้าง instance ของการ์ดที่ counter อยู่เป็น REMOVED เช่นกัน
   │
   └─► หมดเวลา duration → frontend tick เอง + คำนวณใหม่ฝั่ง client จากข้อมูล master
         (เซิร์ฟเวอร์ตัดทิ้งเมื่อหมดอายุตอนคำนวณครั้งถัดไป)
```

### 4.1 Chaos → การ์ด debuff mapping (`sabotageCardKey` ใน `ActiveEffects`)

เก็บเป็น JSON key ใน `ChaosEventDefinition.ActiveEffects` (ไม่ hardcode ในโค้ด, ไม่ต้องแก้ schema) — seed ใน `seed_chaos_events.sql`, patch production ด้วย `migrations/patch_chaos_card_mapping.sql`:

| Chaos EventKey | sabotageCardKey | Attribute mods |
|----------------|-----------------|----------------|
| `TESSAKIT_MOVE_SHOP` | `tessakit_move` | `cart_speed -30%`, `inspection_evasion -25%` |
| `IMPATIENT_CUSTOMER` | `rush_hour` | `queue_endurance -30%` |
| `INGREDIENT_SHORTAGE` | `delivery_delay` | `cart_capacity -20%` |
| `POWER_OUTAGE` | `power_flicker` | `cooking_speed -10%`, `taste_quality -15%` |
| `HEALTH_INSPECTION` | `health_inspection` | `inspection_evasion -40%` |
| `HEAVY_RAIN` | `sudden_rain` | `customer_attraction -50%`, `road_presence -20%` |
| `PAOTUNG_VISIT` / `VIP_CUSTOMER` | — (ไม่มี mapping) | เหตุการณ์เชิงบวก ไม่สร้าง debuff |

ทั้ง `POST /runs/{runId}/chaos-event` (trigger) และ `POST /chaos-events/{id}/respond` คืนฟิลด์ `attributes` = effective attributes ของรันหลัง debuff ถูกสร้าง/ถูกล้างแล้ว (คำนวณหลัง `SaveChanges` แบบเดียวกับ PlayCard) — frontend sync HUD จากค่านี้ได้ทันทีโดยไม่ต้องกะเอง

### 4.2 เวลาตำ canonical จากเซิร์ฟเวอร์ (`timing.poundSecondsEffective`)

Backend คำนวณเวลาตำสำเร็จรูปให้ frontend ใช้ตรง ๆ ในทุก response ที่คืน attributes (StartRun, PlayCard, chaos trigger/respond) และ `GET /runs/{runId}/attributes` (รีเฟรชเมื่อการ์ดหมดอายุ/กลับเข้าเกมหลังรีเฟรช):

```
PoundSecondsEffective = max(1, round(PoundSecondsBase × clamp(100 / pounding_speed, 0.5, 2)) − MortarReduction − LevelBonus)
```

- ใช้ **`pounding_speed` อย่างเดียว** ตาม §3 (cooking_speed ไม่ถูกนำมาเฉลี่ย) — frontend ห้ามแปลงสูตรเอง (fallback เฉพาะเมื่อ backend ไม่ส่ง timing)
- `MortarReduction` = เลเวล `brass_mortar` × `PoundMortarReduction`, `LevelBonus` = `floor(TotalServed/20)` — เซิร์ฟเวอร์อ่านจาก DB ของผู้เล่นเอง
- การ์ด SPEED จากทอยเต๋าเป็น buff ฝั่ง frontend ไม่อยู่ในค่านี้ (หัก `PoundSpeedCardReduction` แยก) — **ข้อจำกัด anti-cheat**: เวลาตำและคะแนนยังคำนวณบนเครื่อง ผู้โจมตีแก้ client ให้ตำ 0 วิ/ส่งคะแนนสูงปลอมได้ มาตรการปัจจุบันคือเช็คที่ `FinishRun` ว่าเวลา elapsed ของรันต้องไม่ต่ำกว่า `TotalServed` วินาที (1 วิ/จาน) และวัตถุดิบต้องมีจริง ส่วนการป้องกันเต็มรูปแบบต้องทำ **server replay** (engine รันจาก seed ที่เซิร์ฟเวอร์กำหนด ตรวจซ้ำฝั่งเซิร์ฟเวอร์) ซึ่งเป็นงานเฟสถัดไป

**ทำไมต้องมี `RunCardInstances`:** เก็บประวัติว่าการ์ดใบไหนถูกเล่นในรันไหน กี่โมง หมดเมื่อไร + snapshot ของ mods กัน master data เปลี่ยนทีหลังแล้วผลย้อนหลังเพี้ยน (pattern เดียวกับ `ChaosEventInstances.EffectSnapshot`)

**ทำไม mods เป็นตารางแยก (`SabotageCardAttributeMods`) ไม่ยัดใน `EffectConfig` JSON:** การ์ด 1 ใบแตะได้หลาย attribute หลายชนิด (FLAT/PERCENT) — ตารางแยก query/คำนวณตรงไปตรงมา ปรับสมดุลด้วย SQL ได้โดยไม่ต้องแก้ JSON (JSON เดิมยังเก็บคำอธิบายฟรีสไตล์ไว้เหมือนเดิม)

## 5. ตารางใหม่ (SQL: `create_player_attributes.sql`)

| ตาราง | บทบาท | Unique |
|-------|-------|--------|
| `Attributes` | master 12 ค่า: กลุ่ม, ประเภท, ฐาน, โต/เลเวล, min/max clamp, ค่าอัปเลเวล | `AttributeKey`, `Code` |
| `PlayerAttributes` | เลเวลของผู้เล่นต่อ attribute (lazy-init เลเวล 1 ทุกตัวเมื่อเรียกครั้งแรก) | `(PlayerPK, AttributePK)` |
| `SabotageCardAttributeMods` | การ์ด 1 ใบ → แก้ attribute ไหน แบบไหน ค่าเท่าไร | `(SabotageCardPK, AttributePK, ModType)` |
| `RunCardInstances` | ประวัติการ์ดที่เล่นจริงในแต่ละรัน + snapshot + วันหมดอายุ | `Code`, index `(SessionPK)` |

ลำดับรันสคริปต์: `create_player_attributes.sql` → `seed_attributes.sql` → `seed_card_attribute_mods.sql` (ในไฟล์สุดท้ายมีการ์ด support ใหม่ 7 ใบ + mapping debuff ของการ์ด sabotage เดิม)

## 6. การ์ดตัวอย่างใน seed

**การ์ดบวกใหม่ (Kind=`support`):** `turbo_cart` (รถเข็น +25%), `golden_sign` (ดึงดูดลูกค้า +20%, โดดเด่น +10%), `standing_fan` (ทนคิว +20%), `sharp_knife` (ตำเร็ว +25%), `secret_recipe` (อร่อย +20%, ทิป +3), `sweet_talk` (เสน่ห์ +25%), `energy_drink` (อึด +20%, ทำอาหารเร็ว +10%)

**การ์ดลบเดิมที่ผูก attribute แล้ว:** `fly_swarm` (ลูกค้า -30%), `sudden_rain` (ลูกค้า -50%), `health_inspection` (หลบตรวจ -40%), `equipment_jam` (ทำอาหาร -30%/ตำ -20%), `tessakit_move` (รถเข็น -30%), `rush_hour` (ทนคิว -30%) ฯลฯ — ปรับค่าได้ใน `seed_card_attribute_mods.sql` ส่วนเดียว

## 7. API ที่เสนอ (implement ทีละจุดถัดไป)

### 7.1 `GET /api/v1/attributes` — หน้าโปรไฟล์/อัปเกรดตัวละคร

```json
{
  "attributes": [
    {
      "attributeKey": "cart_speed",
      "displayName": "ความเร็วรถเข็น",
      "group": "CART",
      "valueType": "PERCENT",
      "level": 3,
      "maxLevel": 20,
      "value": 104,
      "baseValue": 100,
      "growthPerLevel": 2,
      "imageUrl": "/assets/images/attributes/cart_speed.png",
      "levelUpCost": 50,
      "description": "เข็นเร็วขึ้น หลบเจ้าหน้าที่พ้นง่าย"
    }
  ]
}
```

### 7.2 `POST /api/v1/runs` — เพิ่ม `attributes` (effective ตอนเริ่มรัน)

```json
{
  "runId": "...", "stageId": "market_novice",
  "attributes": [
    { "attributeKey": "cart_speed", "group": "CART", "value": 104 },
    { "attributeKey": "tip_chance", "group": "PLAYER", "value": 6 }
  ]
}
```

### 7.3 `POST /api/v1/runs/{runId}/cards/{cardKey}/play` — ใช้การ์ดกลางรัน

คืน `attributes` effective ชุดใหม่ทั้งหมดหลังเล่นการ์ด (frontend อัปเดต HUD ทันที ไม่ต้องคำนวณเอง) พร้อม `energyCost`/`remainingEnergy`; การ์ดซ้ำในรัน (ไม่ใช่ counter) → `409 Card Already Used`, Energy ไม่พอ → `409 Insufficient Energy`

### 7.4 `POST /api/v1/attributes/{attributeKey}/levelup` — อัปเลเวลถาวร

ราคา = `ceil(LevelUpCost × Level ปัจจุบัน)` (coins) โดย `GET /attributes` ส่ง `levelUpCost` (ค่าจาก master) กลับมาด้วยให้ frontend คำนวณราคาเลเวลถัดไปแสดงบนปุ่มได้ตรงกับที่เซิร์ฟเวอร์หักจริง; คืนค่าใหม่ + เหรียญคงเหลือ ใช้สูตรเดียวกับ shop upgrades เดิม

## 8. ลำดับงาน implement ที่แนะนำ

1. รัน SQL 3 ไฟล์บน DB (dev → production) + เช็ค verify queries ท้ายไฟล์
2. Entity 4 ตัว + DbContext config (unique index ต้องตรงกับ SQL เป๊ะ ๆ ไม่งั้น `ON CONFLICT` พังเหมือนรอบก่อน)
3. `GET /api/v1/attributes` + lazy-init PlayerAttributes เลเวล 1
4. ผูก effective attributes เข้า `StartRun` response
5. `POST /runs/{runId}/cards/{cardKey}/play` + `RunCardInstances`
6. `POST /attributes/{key}/levelup` (ไว้ทีหลังได้)
