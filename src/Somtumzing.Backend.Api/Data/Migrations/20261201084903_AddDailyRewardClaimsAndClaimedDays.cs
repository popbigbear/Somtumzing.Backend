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
            migrationBuilder.AddColumn<string>(
                name: "AvatarUrl",
                table: "Users",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "RunsPlayed",
                table: "Users",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "ImageUrl",
                table: "Upgrades",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ImageUrl",
                table: "PlayerIngredients",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ClaimedDays",
                table: "PlayerDailyRewards",
                type: "jsonb",
                nullable: false,
                defaultValueSql: "'[]'::jsonb");

            migrationBuilder.AddColumn<string>(
                name: "ImageUrl",
                table: "PlayerCosmetics",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ImageUrl",
                table: "Missions",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ImageUrl",
                table: "GameEvents",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ImageUrl",
                table: "Achievements",
                type: "text",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "CustomerTables",
                columns: table => new
                {
                    PK = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    Code = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    CreatedDate = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP"),
                    CreatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedDate = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP"),
                    UpdatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    Status = table.Column<string>(type: "character varying(24)", maxLength: 24, nullable: false),
                    TableNumber = table.Column<int>(type: "integer", nullable: false),
                    Capacity = table.Column<int>(type: "integer", nullable: false, defaultValue: 4),
                    InitialStatus = table.Column<string>(type: "character varying(24)", maxLength: 24, nullable: false, defaultValue: "EMPTY"),
                    AssignedCustomerType = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true),
                    AssignedCustomerId = table.Column<int>(type: "integer", nullable: true),
                    PositionX = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                    PositionY = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                    Zone = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    Notes = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CustomerTables", x => x.PK);
                    table.CheckConstraint("CK_CustomerTables_Status", "\"Status\" IN ('ACTIVE', 'INACTIVE')");
                    table.ForeignKey(
                        name: "FK_CustomerTables_Users_CreatedBy",
                        column: x => x.CreatedBy,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CustomerTables_Users_UpdatedBy",
                        column: x => x.UpdatedBy,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "DailyRewardClaims",
                columns: table => new
                {
                    PK = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    Code = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    CreatedDate = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP"),
                    CreatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedDate = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP"),
                    UpdatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    Status = table.Column<string>(type: "character varying(24)", maxLength: 24, nullable: false),
                    PlayerPK = table.Column<Guid>(type: "uuid", nullable: false),
                    Day = table.Column<int>(type: "integer", nullable: false),
                    Coins = table.Column<int>(type: "integer", nullable: false),
                    Streak = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DailyRewardClaims", x => x.PK);
                    table.CheckConstraint("CK_DailyRewardClaims_Status", "\"Status\" IN ('ACTIVE')");
                    table.ForeignKey(
                        name: "FK_DailyRewardClaims_Users_CreatedBy",
                        column: x => x.CreatedBy,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_DailyRewardClaims_Users_PlayerPK",
                        column: x => x.PlayerPK,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_DailyRewardClaims_Users_UpdatedBy",
                        column: x => x.UpdatedBy,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "GameConfigs",
                columns: table => new
                {
                    PK = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    CreatedDate = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP"),
                    CreatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedDate = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP"),
                    UpdatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    Version = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false, defaultValue: "1.0.0"),
                    MaxEnergy = table.Column<int>(type: "integer", nullable: false, defaultValue: 100),
                    EnergyRegenSeconds = table.Column<int>(type: "integer", nullable: false, defaultValue: 300),
                    DailyRewardEnabled = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    MaintenanceMode = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    SupportedPlatforms = table.Column<string[]>(type: "text[]", nullable: false, defaultValueSql: "ARRAY['web','ios','android']"),
                    Customers = table.Column<string[]>(type: "text[]", nullable: false, defaultValueSql: "ARRAY[]::text[]"),
                    RunSeconds = table.Column<int>(type: "integer", nullable: false, defaultValue: 180),
                    MaxPerIngredient = table.Column<int>(type: "integer", nullable: false, defaultValue: 10),
                    MaxWarnings = table.Column<int>(type: "integer", nullable: false, defaultValue: 3),
                    PaotungScansRequired = table.Column<int>(type: "integer", nullable: false, defaultValue: 3),
                    TessakitFine = table.Column<int>(type: "integer", nullable: false, defaultValue: 50),
                    PaotungChance = table.Column<int>(type: "integer", nullable: false, defaultValue: 20),
                    PaotungBonus = table.Column<int>(type: "integer", nullable: false, defaultValue: 100),
                    PaotungFailChance = table.Column<int>(type: "integer", nullable: false, defaultValue: 10),
                    TessakitChancePerSec = table.Column<int>(type: "integer", nullable: false, defaultValue: 5),
                    TessakitWarningSec = table.Column<int>(type: "integer", nullable: false, defaultValue: 10),
                    TableCount = table.Column<int>(type: "integer", nullable: false, defaultValue: 4),
                    DeliveryOrders = table.Column<int>(type: "integer", nullable: false, defaultValue: 2),
                    MaxPowerCards = table.Column<int>(type: "integer", nullable: false, defaultValue: 2),
                    DiceWinCoins = table.Column<int>(type: "integer", nullable: false),
                    DiceLossCoins = table.Column<int>(type: "integer", nullable: false),
                    DiceWinPowerCard = table.Column<bool>(type: "boolean", nullable: false),
                    SpeedCardDurationSec = table.Column<int>(type: "integer", nullable: false),
                    SpeedCardBonusCoins = table.Column<int>(type: "integer", nullable: false),
                    DeliveryTipCoins = table.Column<int>(type: "integer", nullable: false),
                    FleeImmunitySec = table.Column<int>(type: "integer", nullable: false),
                    PoundSecondsBase = table.Column<int>(type: "integer", nullable: false, defaultValue: 10),
                    PoundSecondsPerLevel = table.Column<int>(type: "integer", nullable: false, defaultValue: -1),
                    PoundSpeedCardReduction = table.Column<int>(type: "integer", nullable: false, defaultValue: 2),
                    PoundMortarReduction = table.Column<int>(type: "integer", nullable: false, defaultValue: 1),
                    QueueCapacity = table.Column<int>(type: "integer", nullable: false),
                    UrgentThreshold = table.Column<int>(type: "integer", nullable: false),
                    WarningTimeSec = table.Column<int>(type: "integer", nullable: false),
                    UrgentSlotBase = table.Column<int>(type: "integer", nullable: false),
                    UrgentSlotIntervalSec = table.Column<int>(type: "integer", nullable: false),
                    TablesJson = table.Column<string>(type: "text", nullable: false),
                    DiceRoundsJson = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GameConfigs", x => x.PK);
                });

            migrationBuilder.CreateTable(
                name: "GameConstants",
                columns: table => new
                {
                    PK = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    Code = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    CreatedDate = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP"),
                    CreatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedDate = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP"),
                    UpdatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    Status = table.Column<string>(type: "character varying(24)", maxLength: 24, nullable: false),
                    ConstantKey = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Category = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    DisplayName = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: false),
                    Description = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    ValueJson = table.Column<string>(type: "text", nullable: false, defaultValue: "{}"),
                    SortOrder = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GameConstants", x => x.PK);
                    table.CheckConstraint("CK_GameConstants_Status", "\"Status\" IN ('ACTIVE', 'INACTIVE')");
                    table.ForeignKey(
                        name: "FK_GameConstants_Users_CreatedBy",
                        column: x => x.CreatedBy,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_GameConstants_Users_UpdatedBy",
                        column: x => x.UpdatedBy,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CustomerTables_Code",
                table: "CustomerTables",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CustomerTables_CreatedBy",
                table: "CustomerTables",
                column: "CreatedBy");

            migrationBuilder.CreateIndex(
                name: "IX_CustomerTables_TableNumber",
                table: "CustomerTables",
                column: "TableNumber",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CustomerTables_UpdatedBy",
                table: "CustomerTables",
                column: "UpdatedBy");

            migrationBuilder.CreateIndex(
                name: "IX_DailyRewardClaims_Code",
                table: "DailyRewardClaims",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_DailyRewardClaims_CreatedBy",
                table: "DailyRewardClaims",
                column: "CreatedBy");

            migrationBuilder.CreateIndex(
                name: "IX_DailyRewardClaims_PlayerPK_Day",
                table: "DailyRewardClaims",
                columns: new[] { "PlayerPK", "Day" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_DailyRewardClaims_UpdatedBy",
                table: "DailyRewardClaims",
                column: "UpdatedBy");

            migrationBuilder.CreateIndex(
                name: "IX_GameConstants_Category",
                table: "GameConstants",
                column: "Category");

            migrationBuilder.CreateIndex(
                name: "IX_GameConstants_Code",
                table: "GameConstants",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_GameConstants_ConstantKey",
                table: "GameConstants",
                column: "ConstantKey",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_GameConstants_CreatedBy",
                table: "GameConstants",
                column: "CreatedBy");

            migrationBuilder.CreateIndex(
                name: "IX_GameConstants_UpdatedBy",
                table: "GameConstants",
                column: "UpdatedBy");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CustomerTables");

            migrationBuilder.DropTable(
                name: "DailyRewardClaims");

            migrationBuilder.DropTable(
                name: "GameConfigs");

            migrationBuilder.DropTable(
                name: "GameConstants");

            migrationBuilder.DropColumn(
                name: "AvatarUrl",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "RunsPlayed",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "ImageUrl",
                table: "Upgrades");

            migrationBuilder.DropColumn(
                name: "ImageUrl",
                table: "PlayerIngredients");

            migrationBuilder.DropColumn(
                name: "ClaimedDays",
                table: "PlayerDailyRewards");

            migrationBuilder.DropColumn(
                name: "ImageUrl",
                table: "PlayerCosmetics");

            migrationBuilder.DropColumn(
                name: "ImageUrl",
                table: "Missions");

            migrationBuilder.DropColumn(
                name: "ImageUrl",
                table: "GameEvents");

            migrationBuilder.DropColumn(
                name: "ImageUrl",
                table: "Achievements");
        }
    }
}
