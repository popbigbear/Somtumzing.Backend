# Stage Progression System - Implementation Summary

## อัปเดตล่าสุด: 2026-12-11

### 1. APIs ที่เปลี่ยนแปลง

#### GET /api/v1/stages
**เดิม:** แสดงแค่ข้อมูลด่านและ configs
**ใหม่:** เพิ่มข้อมูล progress ของผู้เล่นในแต่ละด่าน

```json
{
  "stages": [
    {
      "id": "market_novice",
      "name": "ตลาดนัดมือใหม่",
      "sortOrder": 1,
      "requiredUnlockStars": 0,
      "status": "COMPLETED",
      "isUnlocked": true,
      "bestStars": 3,
      "totalStars": 12,
      "bestNetProfit": 4200,
      "playerTotalStars": 5,
      "configs": [...]
    },
    {
      "id": "night_market",
      "name": "ตลาดกลางคืน",
      "sortOrder": 2,
      "requiredUnlockStars": 5,
      "status": "COMPLETED",
      "isUnlocked": true,
      "bestStars": 2,
      "totalStars": 5,
      "bestNetProfit": 9500,
      "playerTotalStars": 5,
      "configs": [...]
    },
    {
      "id": "festival_plaza",
      "name": "สนามเทศกาล",
      "sortOrder": 3,
      "requiredUnlockStars": 15,
      "status": "LOCKED",
      "isUnlocked": false,
      "bestStars": 0,
      "totalStars": 0,
      "bestNetProfit": 0,
      "playerTotalStars": 5,
      "configs": [...]
    }
  ]
}
```

**Fields ใหม่:**
| Field | Type | Description |
|-------|------|-------------|
| `status` | string | `LOCKED`, `UNLOCKED`, `COMPLETED` |
| `isUnlocked` | bool | true ถ้าเล่นด่านได้ |
| `bestStars` | int | ดาวดีที่สุดในด่านนี้ (0-3) |
| `totalStars` | int | ดาวรวมที่เคยได้ในด่านนี้ (สะสม) |
| `bestNetProfit` | decimal | กำไรสูงสุดในด่านนี้ |
| `playerTotalStars` | int | ดาวรวมของผู้เล่น (sum ของ bestStars ทุกด่าน) |

#### GET /api/v1/stages/{stageId}/config
**ใหม่:** เพิ่ม player progress

```json
{
  "stageId": "market_novice",
  "stageName": "ตลาดนัดมือใหม่",
  "configVersion": 1,
  "requiredUnlockStars": 0,
  "targetSalesAmount": 5000,
  "durationSeconds": 180,
  "maxTableCapacity": 4,
  "deliveryQueueLimit": 3,
  "rawMaterialCostRate": 0.30,
  "rulesetKey": "DEFAULT",
  "activeChaosMechanics": ["PAOTUNG_VISIT", "IMPATIENT_CUSTOMER"],
  "chaosConfig": "{...}",
  "playerStatus": "COMPLETED",
  "isUnlocked": true,
  "bestStars": 3,
  "totalStarsEarned": 12,
  "bestNetProfit": 4200,
  "playerTotalStars": 5
}
```

#### POST /api/v1/runs (StartRun)
**เดิม:** `POST /api/v1/runs` (ไม่มี params)
**ใหม่:** รองรับ query params (optional เพื่อ backward compatible)

```
POST /api/v1/runs?stageId=night_market&configVersion=1
```

**Response ใหม่:**
```json
{
  "runId": "uuid-...",
  "status": "IN_PROGRESS",
  "startedAt": "2026-12-11T10:30:00Z",
  "stageId": "market_novice",
  "stageName": "ตลาดนัดมือใหม่",
  "configVersion": 1,
  "durationSeconds": 180,
  "targetSalesAmount": 5000,
  "maxTableCapacity": 4,
  "deliveryQueueLimit": 3
}
```

**Error ใหม่:**
- `404` - ไม่พบด่าน
- `409` - ด่านยังไม่ปลดล็อก

```json
{
  "title": "Stage Locked",
  "status": 409,
  "detail": "ด่าน 'ตลาดกลางคืน' ยังไม่ปลดล็อก (ต้องการ 5 ดาว มี 3 ดาว)."
}
```

#### POST /api/v1/runs/{runId}/finish (FinishRun)
**Response ใหม่:** เพิ่มข้อมูลผลลัพธ์ด่าน

```json
{
  "runId": "uuid-...",
  "score": 5500,
  "coinsEarned": 550,
  "totalCoins": 10550,
  "newBestScore": true,
  "consumedIngredients": {"chili": 42, "lime": 42, ...},
  "grossRevenue": 5500,
  "netProfit": 3850,
  "earnedStars": 3,
  "targetReached": true
}
```

**Fields ใหม่:**
| Field | Type | Description |
|-------|------|-------------|
| `grossRevenue` | decimal | ยอดขายรวม (= Score) |
| `netProfit` | decimal | กำไรสุทธิ (Gross × (1 - CostRate)) |
| `earnedStars` | int | ดาวที่ได้ในรันนี้ (0-3) |
| `targetReached` | bool | ถึงเป้าหมายหรือไม่ |

---

### 2. ตรรกะการคำนวณดาว (Star Calculation)

```
Ratio = GrossRevenue / TargetSalesAmount

✅ ≥ 100% → 3 ดาว (Target Reached)
⭐ ≥ 70%  → 2 ดาว
⭐ ≥ 40%  → 1 ดาว
❌ < 40%  → 0 ดาว
```

**ตัวอย่าง Stage 1 (Target = 5,000):**
| GrossRevenue | Ratio | Stars |
|--------------|-------|-------|
| 6,000 | 120% | 3 ⭐⭐⭐ |
| 5,000 | 100% | 3 ⭐⭐⭐ |
| 3,800 | 76% | 2 ⭐⭐ |
| 3,500 | 70% | 2 ⭐⭐ |
| 2,500 | 50% | 1 ⭐ |
| 2,000 | 40% | 1 ⭐ |
| 1,800 | 36% | 0 |

---

### 3. การคำนวณ NetProfit

```
NetProfit = GrossRevenue × (1 - RawMaterialCostRate)
```

| Stage | CostRate | ตัวอย่าง: Gross=5,000 | NetProfit |
|-------|----------|----------------------|-----------|
| market_novice | 30% | 5,000 | 3,500 |
| night_market | 25% | 5,000 | 3,750 |
| festival_plaza | 20% | 5,000 | 4,000 |

---

### 4. PlayerStageProgress Logic

**เมื่อจบเกม (FinishRun):**
1. หา progress เดิม (UserPK + StagePK)
2. ถ้าไม่มี → สร้างใหม่
3. อัปเดต:
   - `BestStars = MAX(old, earnedStars)`
   - `TotalStars += earnedStars` (สะสม)
   - `BestNetProfit = MAX(old, netProfit)`
   - `FirstCompletedDate` = ถ้าถึง target ครั้งแรก
   - `LastPlayedDate` = now
   - `Status` = `COMPLETED` ถ้า BestStars > 0, ไม่งั้น `UNLOCKED`

**การปลดล็อกด่าน:**
```
PlayerTotalStars = SUM(TotalStars สะสมของทุกด่าน)   // cumulative stars ตามสเปก docs/API-Specification.md

ด่านปลดล็อกถ้า: PlayerTotalStars >= Stage.RequiredUnlockStars
```

---

### 5. GameSessions Logic

**เมื่อเริ่มเกม (StartRun):**
- สร้าง GameSession สถานะ `ACTIVE`
- บันทึก StagePK, ConfigVersion, RulesetKey

**เมื่อจบเกม (FinishRun):**
- อัปเดตสถานะเป็น `COMPLETED`
- บันทึก `GrossRevenue`, `NetProfit`, `EarnedStars`
- บันทึก `EndedDate`, `SettledDate`

---

### 6. Scripts สำหรับทดสอบ

| Script | คำอธิบาย |
|--------|----------|
| `migrations/seed_player_stage_progress.sql` | สร้าง progress + sessions แบบ random สำหรับทุก player |
| `seed_test_player_progress.sql` | สร้างข้อมูลแบบ manual สำหรับ 1 player (อ่านง่าย แก้ไขง่าย) |

**วิธีใช้ seed_test_player_progress.sql:**
1. ดึง UUID ของผู้เล่น: `SELECT "Id", "Email" FROM "Users" LIMIT 5;`
2. แทน `'YOUR_PLAYER_UUID'` ด้วย UUID จริง (มี 2 จุดในไฟล์)
3. รัน script

---

### 7. Frontend Implementation Checklist

- [ ] แสดงด่านที่ล็อก (status=LOCKED, isUnlocked=false) ด้วยไอคอนแม่กุญแจ
- [ ] แสดงดาวที่ได้ในแต่ละด่าน (bestStars: 0-3)
- [ ] แสดงดาวรวมของผู้เล่น (playerTotalStars)
- [ ] แสดงข้อความ "ต้องการ X ดาว" สำหรับด่านที่ล็อค (requiredUnlockStars vs playerTotalStars)
- [ ] ส่ง stageId ไปกับ POST /runs เมื่อเริ่มเกม
- [ ] แสดง earnedStars และ targetReached หลังจบเกม
- [ ] แสดง grossRevenue และ netProfit ในหน้า result
