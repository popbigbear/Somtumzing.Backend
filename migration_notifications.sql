-- Migration: Add Notifications table
-- Run this on production database

CREATE TABLE IF NOT EXISTS "Notifications" (
    "PK" uuid NOT NULL DEFAULT (gen_random_uuid()),
    "Code" character varying(40) NOT NULL,
    "CreatedDate" timestamp with time zone NOT NULL DEFAULT (CURRENT_TIMESTAMP),
    "CreatedBy" uuid,
    "UpdatedDate" timestamp with time zone NOT NULL DEFAULT (CURRENT_TIMESTAMP),
    "UpdatedBy" uuid,
    "Status" character varying(24) NOT NULL DEFAULT 'ACTIVE',
    "PlayerPK" uuid NOT NULL,
    "Title" character varying(256) NOT NULL,
    "Description" character varying(1024) NOT NULL,
    "Kind" character varying(32) NOT NULL,
    "Read" boolean NOT NULL DEFAULT false,
    CONSTRAINT "PK_Notifications" PRIMARY KEY ("PK"),
    CONSTRAINT "CK_Notifications_Status" CHECK ("Status" IN ('ACTIVE')),
    CONSTRAINT "FK_Notifications_Users_CreatedBy" FOREIGN KEY ("CreatedBy") REFERENCES "Users" ("Id") ON DELETE RESTRICT,
    CONSTRAINT "FK_Notifications_Users_PlayerPK" FOREIGN KEY ("PlayerPK") REFERENCES "Users" ("Id") ON DELETE CASCADE,
    CONSTRAINT "FK_Notifications_Users_UpdatedBy" FOREIGN KEY ("UpdatedBy") REFERENCES "Users" ("Id") ON DELETE RESTRICT
);

CREATE INDEX IF NOT EXISTS "IX_Notifications_PlayerPK_Read" ON "Notifications" ("PlayerPK", "Read");
CREATE UNIQUE INDEX IF NOT EXISTS "IX_Notifications_Code" ON "Notifications" ("Code");

-- Mark migration as applied
INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion") 
VALUES ('20261203_NotificationsTable', '10.0.4')
ON CONFLICT DO NOTHING;