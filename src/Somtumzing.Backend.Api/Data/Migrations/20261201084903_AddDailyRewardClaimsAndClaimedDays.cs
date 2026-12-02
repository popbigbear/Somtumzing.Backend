using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Somtumzing.Backend.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddDailyRewardClaimsAndClaimedDays : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Add ClaimedDays column if not exists
            migrationBuilder.Sql(@"
                DO $$
                BEGIN
                    IF NOT EXISTS (
                        SELECT 1 FROM information_schema.columns 
                        WHERE table_name = 'PlayerDailyRewards' AND column_name = 'ClaimedDays'
                    ) THEN
                        ALTER TABLE ""PlayerDailyRewards"" 
                        ADD COLUMN ""ClaimedDays"" text NOT NULL DEFAULT '[]';
                    END IF;
                END $$;
            ");

            // Create DailyRewardClaims table if not exists
            migrationBuilder.Sql(@"
                CREATE TABLE IF NOT EXISTS ""DailyRewardClaims"" (
                    ""PK"" uuid NOT NULL DEFAULT (gen_random_uuid()),
                    ""Code"" character varying(40) NOT NULL,
                    ""CreatedDate"" timestamp with time zone NOT NULL DEFAULT (CURRENT_TIMESTAMP),
                    ""CreatedBy"" uuid,
                    ""UpdatedDate"" timestamp with time zone NOT NULL DEFAULT (CURRENT_TIMESTAMP),
                    ""UpdatedBy"" uuid,
                    ""Status"" character varying(24) NOT NULL DEFAULT 'ACTIVE',
                    ""PlayerPK"" uuid NOT NULL,
                    ""Day"" integer NOT NULL,
                    ""Coins"" integer NOT NULL,
                    ""Streak"" integer NOT NULL,
                    CONSTRAINT ""PK_DailyRewardClaims"" PRIMARY KEY (""PK""),
                    CONSTRAINT ""CK_DailyRewardClaims_Status"" CHECK (""Status"" IN ('ACTIVE')),
                    CONSTRAINT ""FK_DailyRewardClaims_Users_CreatedBy"" FOREIGN KEY (""CreatedBy"") REFERENCES ""Users"" (""Id"") ON DELETE RESTRICT,
                    CONSTRAINT ""FK_DailyRewardClaims_Users_PlayerPK"" FOREIGN KEY (""PlayerPK"") REFERENCES ""Users"" (""Id"") ON DELETE RESTRICT,
                    CONSTRAINT ""FK_DailyRewardClaims_Users_UpdatedBy"" FOREIGN KEY (""UpdatedBy"") REFERENCES ""Users"" (""Id"") ON DELETE RESTRICT
                );
            ");

            // Create unique index on PlayerPK, Day if not exists
            migrationBuilder.Sql(@"
                CREATE UNIQUE INDEX IF NOT EXISTS ""IX_DailyRewardClaims_PlayerPK_Day"" 
                ON ""DailyRewardClaims"" (""PlayerPK"", ""Day"");
            ");

            // Create unique index on Code if not exists
            migrationBuilder.Sql(@"
                CREATE UNIQUE INDEX IF NOT EXISTS ""IX_DailyRewardClaims_Code"" 
                ON ""DailyRewardClaims"" (""Code"");
            ");

            // Create index on CreatedBy if not exists
            migrationBuilder.Sql(@"
                CREATE INDEX IF NOT EXISTS ""IX_DailyRewardClaims_CreatedBy"" 
                ON ""DailyRewardClaims"" (""CreatedBy"");
            ");

            // Create index on UpdatedBy if not exists
            migrationBuilder.Sql(@"
                CREATE INDEX IF NOT EXISTS ""IX_DailyRewardClaims_UpdatedBy"" 
                ON ""DailyRewardClaims"" (""UpdatedBy"");
            ");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Drop table if exists
            migrationBuilder.Sql(@"DROP TABLE IF EXISTS ""DailyRewardClaims"";");

            // Drop column if exists
            migrationBuilder.Sql(@"
                DO $$
                BEGIN
                    IF EXISTS (
                        SELECT 1 FROM information_schema.columns 
                        WHERE table_name = 'PlayerDailyRewards' AND column_name = 'ClaimedDays'
                    ) THEN
                        ALTER TABLE ""PlayerDailyRewards"" DROP COLUMN ""ClaimedDays"";
                    END IF;
                END $$;
            ");
        }
    }
}