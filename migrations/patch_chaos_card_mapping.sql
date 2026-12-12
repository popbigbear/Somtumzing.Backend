-- ============================================
-- Patch ChaosEventDefinitions.ActiveEffects with sabotageCardKey
-- Idempotent: safe to run multiple times on production.
-- Maps chaos events to debuff cards applied automatically on trigger.
-- PAOTUNG_VISIT / VIP_CUSTOMER intentionally unmapped (no debuff card).
-- ============================================

UPDATE "ChaosEventDefinitions"
SET "ActiveEffects" = (("ActiveEffects")::jsonb || '{"sabotageCardKey":"tessakit_move"}'::jsonb),
    "UpdatedDate" = NOW()
WHERE "EventKey" = 'TESSAKIT_MOVE_SHOP';

UPDATE "ChaosEventDefinitions"
SET "ActiveEffects" = (("ActiveEffects")::jsonb || '{"sabotageCardKey":"rush_hour"}'::jsonb),
    "UpdatedDate" = NOW()
WHERE "EventKey" = 'IMPATIENT_CUSTOMER';

UPDATE "ChaosEventDefinitions"
SET "ActiveEffects" = (("ActiveEffects")::jsonb || '{"sabotageCardKey":"delivery_delay"}'::jsonb),
    "UpdatedDate" = NOW()
WHERE "EventKey" = 'INGREDIENT_SHORTAGE';

UPDATE "ChaosEventDefinitions"
SET "ActiveEffects" = (("ActiveEffects")::jsonb || '{"sabotageCardKey":"power_flicker"}'::jsonb),
    "UpdatedDate" = NOW()
WHERE "EventKey" = 'POWER_OUTAGE';

UPDATE "ChaosEventDefinitions"
SET "ActiveEffects" = (("ActiveEffects")::jsonb || '{"sabotageCardKey":"health_inspection"}'::jsonb),
    "UpdatedDate" = NOW()
WHERE "EventKey" = 'HEALTH_INSPECTION';

UPDATE "ChaosEventDefinitions"
SET "ActiveEffects" = (("ActiveEffects")::jsonb || '{"sabotageCardKey":"sudden_rain"}'::jsonb),
    "UpdatedDate" = NOW()
WHERE "EventKey" = 'HEAVY_RAIN';

-- Verify
SELECT "EventKey" AS event_key,
       "ActiveEffects" AS active_effects,
       (("ActiveEffects")::jsonb ->> 'sabotageCardKey') AS sabotage_card_key
FROM "ChaosEventDefinitions"
ORDER BY "EventKey";
