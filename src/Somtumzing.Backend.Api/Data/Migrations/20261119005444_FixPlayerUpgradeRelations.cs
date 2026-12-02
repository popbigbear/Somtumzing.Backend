using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Somtumzing.Backend.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class FixPlayerUpgradeRelations : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Only add the foreign key that was missing - tables already exist from initial schema
            // Check if FK already exists before adding (idempotent)
            migrationBuilder.Sql(@"
                DO $$
                BEGIN
                    IF NOT EXISTS (
                        SELECT 1 FROM pg_constraint 
                        WHERE conname = 'FK_PlayerUpgrades_Users_PlayerPK'
                    ) THEN
                        ALTER TABLE ""PlayerUpgrades"" 
                        ADD CONSTRAINT ""FK_PlayerUpgrades_Users_PlayerPK"" 
                        FOREIGN KEY (""PlayerPK"") REFERENCES ""Users""(""Id"") ON DELETE RESTRICT;
                    END IF;
                END $$;
            ");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Drop the foreign key if it exists
            migrationBuilder.Sql(@"
                DO $$
                BEGIN
                    IF EXISTS (
                        SELECT 1 FROM pg_constraint 
                        WHERE conname = 'FK_PlayerUpgrades_Users_PlayerPK'
                    ) THEN
                        ALTER TABLE ""PlayerUpgrades"" 
                        DROP CONSTRAINT ""FK_PlayerUpgrades_Users_PlayerPK"";
                    END IF;
                END $$;
            ");
        }
    }
}