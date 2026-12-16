using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Somtumzing.Backend.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddPolicyAcceptanceFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_PlayerIngredients_PlayerPK_ItemKey",
                table: "PlayerIngredients");

            migrationBuilder.DropColumn(
                name: "ImageUrl",
                table: "PlayerIngredients");

            migrationBuilder.AddColumn<string>(
                name: "DeviceId",
                table: "Users",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Diamonds",
                table: "Users",
                type: "integer",
                nullable: false,
                defaultValue: 30);

            migrationBuilder.AddColumn<bool>(
                name: "IsMember",
                table: "Users",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "LastEnergyRecoveryAt",
                table: "Users",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PinHash",
                table: "Users",
                type: "character varying(256)",
                maxLength: 256,
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "PolicyAcceptedAt",
                table: "Users",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PolicyVersion",
                table: "Users",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "BackgroundUrl",
                table: "Stages",
                type: "character varying(260)",
                maxLength: 260,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ImageUrl",
                table: "SabotageCards",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "IngredientPK",
                table: "PlayerIngredients",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AlterColumn<string>(
                name: "ClaimedDays",
                table: "PlayerDailyRewards",
                type: "jsonb",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "text");

            migrationBuilder.AddColumn<Guid>(
                name: "CosmeticPK",
                table: "PlayerCosmetics",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "Attributes",
                columns: table => new
                {
                    PK = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    Code = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    CreatedDate = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP"),
                    CreatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedDate = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP"),
                    UpdatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    Status = table.Column<string>(type: "character varying(24)", maxLength: 24, nullable: false),
                    AttributeKey = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    DisplayName = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: false),
                    Description = table.Column<string>(type: "text", nullable: true),
                    ImageUrl = table.Column<string>(type: "text", nullable: true),
                    AttributeGroup = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    ValueType = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    BaseValue = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    GrowthPerLevel = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    MaxLevel = table.Column<int>(type: "integer", nullable: false),
                    MinValue = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    MaxValue = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    LevelUpCost = table.Column<decimal>(type: "numeric(20,4)", precision: 20, scale: 4, nullable: false),
                    SortOrder = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Attributes", x => x.PK);
                    table.CheckConstraint("CK_Attributes_Status", "\"Status\" IN ('ACTIVE', 'INACTIVE')");
                    table.ForeignKey(
                        name: "FK_Attributes_Users_CreatedBy",
                        column: x => x.CreatedBy,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Attributes_Users_UpdatedBy",
                        column: x => x.UpdatedBy,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Cosmetics",
                columns: table => new
                {
                    PK = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    Code = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    CreatedDate = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP"),
                    CreatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedDate = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP"),
                    UpdatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    Status = table.Column<string>(type: "character varying(24)", maxLength: 24, nullable: false),
                    CosmeticKey = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    DisplayName = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: false),
                    Category = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    CurrencyCode = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    Price = table.Column<decimal>(type: "numeric(20,4)", precision: 20, scale: 4, nullable: false),
                    Description = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    ImageUrl = table.Column<string>(type: "text", nullable: true),
                    SortOrder = table.Column<int>(type: "integer", nullable: false),
                    IsLimited = table.Column<bool>(type: "boolean", nullable: false),
                    LimitedUntil = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Cosmetics", x => x.PK);
                    table.CheckConstraint("CK_Cosmetics_Status", "\"Status\" IN ('PUBLISHED', 'DRAFT', 'ARCHIVED')");
                    table.ForeignKey(
                        name: "FK_Cosmetics_Users_CreatedBy",
                        column: x => x.CreatedBy,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Cosmetics_Users_UpdatedBy",
                        column: x => x.UpdatedBy,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Ingredients",
                columns: table => new
                {
                    PK = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    Code = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    CreatedDate = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP"),
                    UpdatedDate = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP"),
                    Status = table.Column<string>(type: "character varying(24)", maxLength: 24, nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    ItemKey = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    DisplayName = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: false),
                    Description = table.Column<string>(type: "text", nullable: false),
                    ImageUrl = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    PricePerUnit = table.Column<int>(type: "integer", nullable: false),
                    BaseMaxQuantity = table.Column<int>(type: "integer", nullable: false),
                    MaxQuantityPerLevel = table.Column<int>(type: "integer", nullable: false),
                    SortOrder = table.Column<int>(type: "integer", nullable: false),
                    Category = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Ingredients", x => x.PK);
                    table.CheckConstraint("CK_Ingredients_Status", "\"Status\" IN ('ACTIVE')");
                    table.ForeignKey(
                        name: "FK_Ingredients_Users_CreatedBy",
                        column: x => x.CreatedBy,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Ingredients_Users_UpdatedBy",
                        column: x => x.UpdatedBy,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "MenuRecipes",
                columns: table => new
                {
                    PK = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    Code = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    CreatedDate = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP"),
                    CreatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedDate = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP"),
                    UpdatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    Status = table.Column<string>(type: "character varying(24)", maxLength: 24, nullable: false),
                    MenuKey = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    DisplayName = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: false),
                    SortOrder = table.Column<int>(type: "integer", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MenuRecipes", x => x.PK);
                    table.CheckConstraint("CK_MenuRecipes_Status", "\"Status\" IN ('ACTIVE', 'INACTIVE')");
                    table.ForeignKey(
                        name: "FK_MenuRecipes_Users_CreatedBy",
                        column: x => x.CreatedBy,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MenuRecipes_Users_UpdatedBy",
                        column: x => x.UpdatedBy,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Notifications",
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
                    Title = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    Description = table.Column<string>(type: "character varying(1024)", maxLength: 1024, nullable: false),
                    Kind = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    Read = table.Column<bool>(type: "boolean", nullable: false),
                    ScheduledAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    TargetAudience = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: true),
                    MinLevel = table.Column<int>(type: "integer", nullable: true),
                    MaxLevel = table.Column<int>(type: "integer", nullable: true),
                    CampaignId = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Notifications", x => x.PK);
                    table.CheckConstraint("CK_Notifications_Status", "\"Status\" IN ('ACTIVE')");
                    table.ForeignKey(
                        name: "FK_Notifications_Users_CreatedBy",
                        column: x => x.CreatedBy,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Notifications_Users_PlayerPK",
                        column: x => x.PlayerPK,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Notifications_Users_UpdatedBy",
                        column: x => x.UpdatedBy,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Policies",
                columns: table => new
                {
                    PK = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    Code = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    CreatedDate = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP"),
                    CreatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedDate = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP"),
                    UpdatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    Status = table.Column<string>(type: "character varying(24)", maxLength: 24, nullable: false),
                    PolicyKey = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Title = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    Version = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    Content = table.Column<string>(type: "text", nullable: false),
                    EffectiveFromUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    EffectiveToUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    PublishedDate = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    SortOrder = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Policies", x => x.PK);
                    table.CheckConstraint("CK_Policies_Status", "\"Status\" IN ('DRAFT', 'PUBLISHED', 'RETIRED')");
                    table.ForeignKey(
                        name: "FK_Policies_Users_CreatedBy",
                        column: x => x.CreatedBy,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Policies_Users_UpdatedBy",
                        column: x => x.UpdatedBy,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "RunCardInstances",
                columns: table => new
                {
                    PK = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    Code = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    CreatedDate = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP"),
                    CreatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedDate = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP"),
                    UpdatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    Status = table.Column<string>(type: "character varying(24)", maxLength: 24, nullable: false),
                    SessionPK = table.Column<Guid>(type: "uuid", nullable: false),
                    SabotageCardPK = table.Column<Guid>(type: "uuid", nullable: false),
                    PlayedByUserPK = table.Column<Guid>(type: "uuid", nullable: false),
                    PlayedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    ExpiresAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    EffectSnapshot = table.Column<string>(type: "jsonb", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RunCardInstances", x => x.PK);
                    table.CheckConstraint("CK_RunCardInstances_Status", "\"Status\" IN ('ACTIVE', 'REMOVED')");
                    table.ForeignKey(
                        name: "FK_RunCardInstances_GameSessions_SessionPK",
                        column: x => x.SessionPK,
                        principalTable: "GameSessions",
                        principalColumn: "PK",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_RunCardInstances_SabotageCards_SabotageCardPK",
                        column: x => x.SabotageCardPK,
                        principalTable: "SabotageCards",
                        principalColumn: "PK",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_RunCardInstances_Users_CreatedBy",
                        column: x => x.CreatedBy,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_RunCardInstances_Users_PlayedByUserPK",
                        column: x => x.PlayedByUserPK,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_RunCardInstances_Users_UpdatedBy",
                        column: x => x.UpdatedBy,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PlayerAttributes",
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
                    AttributePK = table.Column<Guid>(type: "uuid", nullable: false),
                    AttributeKey = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Level = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PlayerAttributes", x => x.PK);
                    table.CheckConstraint("CK_PlayerAttributes_Status", "\"Status\" IN ('ACTIVE', 'INACTIVE')");
                    table.ForeignKey(
                        name: "FK_PlayerAttributes_Attributes_AttributePK",
                        column: x => x.AttributePK,
                        principalTable: "Attributes",
                        principalColumn: "PK",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PlayerAttributes_Users_CreatedBy",
                        column: x => x.CreatedBy,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PlayerAttributes_Users_PlayerPK",
                        column: x => x.PlayerPK,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PlayerAttributes_Users_UpdatedBy",
                        column: x => x.UpdatedBy,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SabotageCardAttributeMods",
                columns: table => new
                {
                    PK = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    Code = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    CreatedDate = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP"),
                    CreatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedDate = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP"),
                    UpdatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    Status = table.Column<string>(type: "character varying(24)", maxLength: 24, nullable: false),
                    SabotageCardPK = table.Column<Guid>(type: "uuid", nullable: false),
                    AttributePK = table.Column<Guid>(type: "uuid", nullable: false),
                    AttributeKey = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    ModType = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    Value = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SabotageCardAttributeMods", x => x.PK);
                    table.CheckConstraint("CK_SabotageCardAttributeMods_Status", "\"Status\" IN ('ACTIVE', 'INACTIVE')");
                    table.ForeignKey(
                        name: "FK_SabotageCardAttributeMods_Attributes_AttributePK",
                        column: x => x.AttributePK,
                        principalTable: "Attributes",
                        principalColumn: "PK",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SabotageCardAttributeMods_SabotageCards_SabotageCardPK",
                        column: x => x.SabotageCardPK,
                        principalTable: "SabotageCards",
                        principalColumn: "PK",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SabotageCardAttributeMods_Users_CreatedBy",
                        column: x => x.CreatedBy,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SabotageCardAttributeMods_Users_UpdatedBy",
                        column: x => x.UpdatedBy,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "MenuRecipeIngredients",
                columns: table => new
                {
                    PK = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    Code = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    CreatedDate = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP"),
                    CreatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedDate = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP"),
                    UpdatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    Status = table.Column<string>(type: "character varying(24)", maxLength: 24, nullable: false),
                    MenuRecipePK = table.Column<Guid>(type: "uuid", nullable: false),
                    IngredientPK = table.Column<Guid>(type: "uuid", nullable: false),
                    ItemKey = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Quantity = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MenuRecipeIngredients", x => x.PK);
                    table.CheckConstraint("CK_MenuRecipeIngredients_Status", "\"Status\" IN ('ACTIVE', 'INACTIVE')");
                    table.ForeignKey(
                        name: "FK_MenuRecipeIngredients_Ingredients_IngredientPK",
                        column: x => x.IngredientPK,
                        principalTable: "Ingredients",
                        principalColumn: "PK",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MenuRecipeIngredients_MenuRecipes_MenuRecipePK",
                        column: x => x.MenuRecipePK,
                        principalTable: "MenuRecipes",
                        principalColumn: "PK",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MenuRecipeIngredients_Users_CreatedBy",
                        column: x => x.CreatedBy,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MenuRecipeIngredients_Users_UpdatedBy",
                        column: x => x.UpdatedBy,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Users_Email",
                table: "Users",
                column: "Email",
                unique: true,
                filter: "\"Email\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_PlayerIngredients_IngredientPK",
                table: "PlayerIngredients",
                column: "IngredientPK");

            migrationBuilder.CreateIndex(
                name: "IX_PlayerIngredients_PlayerPK_IngredientPK",
                table: "PlayerIngredients",
                columns: new[] { "PlayerPK", "IngredientPK" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PlayerCosmetics_CosmeticPK",
                table: "PlayerCosmetics",
                column: "CosmeticPK");

            migrationBuilder.CreateIndex(
                name: "IX_Attributes_AttributeKey",
                table: "Attributes",
                column: "AttributeKey",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Attributes_Code",
                table: "Attributes",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Attributes_CreatedBy",
                table: "Attributes",
                column: "CreatedBy");

            migrationBuilder.CreateIndex(
                name: "IX_Attributes_UpdatedBy",
                table: "Attributes",
                column: "UpdatedBy");

            migrationBuilder.CreateIndex(
                name: "IX_Cosmetics_Category",
                table: "Cosmetics",
                column: "Category");

            migrationBuilder.CreateIndex(
                name: "IX_Cosmetics_Code",
                table: "Cosmetics",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Cosmetics_CosmeticKey",
                table: "Cosmetics",
                column: "CosmeticKey",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Cosmetics_CreatedBy",
                table: "Cosmetics",
                column: "CreatedBy");

            migrationBuilder.CreateIndex(
                name: "IX_Cosmetics_UpdatedBy",
                table: "Cosmetics",
                column: "UpdatedBy");

            migrationBuilder.CreateIndex(
                name: "IX_Ingredients_Code",
                table: "Ingredients",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Ingredients_CreatedBy",
                table: "Ingredients",
                column: "CreatedBy");

            migrationBuilder.CreateIndex(
                name: "IX_Ingredients_ItemKey",
                table: "Ingredients",
                column: "ItemKey",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Ingredients_UpdatedBy",
                table: "Ingredients",
                column: "UpdatedBy");

            migrationBuilder.CreateIndex(
                name: "IX_MenuRecipeIngredients_Code",
                table: "MenuRecipeIngredients",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MenuRecipeIngredients_CreatedBy",
                table: "MenuRecipeIngredients",
                column: "CreatedBy");

            migrationBuilder.CreateIndex(
                name: "IX_MenuRecipeIngredients_IngredientPK",
                table: "MenuRecipeIngredients",
                column: "IngredientPK");

            migrationBuilder.CreateIndex(
                name: "IX_MenuRecipeIngredients_MenuRecipePK_IngredientPK",
                table: "MenuRecipeIngredients",
                columns: new[] { "MenuRecipePK", "IngredientPK" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MenuRecipeIngredients_UpdatedBy",
                table: "MenuRecipeIngredients",
                column: "UpdatedBy");

            migrationBuilder.CreateIndex(
                name: "IX_MenuRecipes_Code",
                table: "MenuRecipes",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MenuRecipes_CreatedBy",
                table: "MenuRecipes",
                column: "CreatedBy");

            migrationBuilder.CreateIndex(
                name: "IX_MenuRecipes_MenuKey",
                table: "MenuRecipes",
                column: "MenuKey",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MenuRecipes_UpdatedBy",
                table: "MenuRecipes",
                column: "UpdatedBy");

            migrationBuilder.CreateIndex(
                name: "IX_Notifications_CampaignId",
                table: "Notifications",
                column: "CampaignId",
                filter: "\"CampaignId\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Notifications_Code",
                table: "Notifications",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Notifications_CreatedBy",
                table: "Notifications",
                column: "CreatedBy");

            migrationBuilder.CreateIndex(
                name: "IX_Notifications_PlayerPK_Read",
                table: "Notifications",
                columns: new[] { "PlayerPK", "Read" });

            migrationBuilder.CreateIndex(
                name: "IX_Notifications_UpdatedBy",
                table: "Notifications",
                column: "UpdatedBy");

            migrationBuilder.CreateIndex(
                name: "IX_PlayerAttributes_AttributePK",
                table: "PlayerAttributes",
                column: "AttributePK");

            migrationBuilder.CreateIndex(
                name: "IX_PlayerAttributes_Code",
                table: "PlayerAttributes",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PlayerAttributes_CreatedBy",
                table: "PlayerAttributes",
                column: "CreatedBy");

            migrationBuilder.CreateIndex(
                name: "IX_PlayerAttributes_PlayerPK_AttributePK",
                table: "PlayerAttributes",
                columns: new[] { "PlayerPK", "AttributePK" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PlayerAttributes_UpdatedBy",
                table: "PlayerAttributes",
                column: "UpdatedBy");

            migrationBuilder.CreateIndex(
                name: "IX_Policies_Code",
                table: "Policies",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Policies_CreatedBy",
                table: "Policies",
                column: "CreatedBy");

            migrationBuilder.CreateIndex(
                name: "IX_Policies_PolicyKey_Status_EffectiveFromUtc",
                table: "Policies",
                columns: new[] { "PolicyKey", "Status", "EffectiveFromUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_Policies_PolicyKey_Version",
                table: "Policies",
                columns: new[] { "PolicyKey", "Version" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Policies_UpdatedBy",
                table: "Policies",
                column: "UpdatedBy");

            migrationBuilder.CreateIndex(
                name: "IX_RunCardInstances_Code",
                table: "RunCardInstances",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RunCardInstances_CreatedBy",
                table: "RunCardInstances",
                column: "CreatedBy");

            migrationBuilder.CreateIndex(
                name: "IX_RunCardInstances_PlayedByUserPK",
                table: "RunCardInstances",
                column: "PlayedByUserPK");

            migrationBuilder.CreateIndex(
                name: "IX_RunCardInstances_SabotageCardPK",
                table: "RunCardInstances",
                column: "SabotageCardPK");

            migrationBuilder.CreateIndex(
                name: "IX_RunCardInstances_SessionPK",
                table: "RunCardInstances",
                column: "SessionPK");

            migrationBuilder.CreateIndex(
                name: "IX_RunCardInstances_UpdatedBy",
                table: "RunCardInstances",
                column: "UpdatedBy");

            migrationBuilder.CreateIndex(
                name: "IX_SabotageCardAttributeMods_AttributePK",
                table: "SabotageCardAttributeMods",
                column: "AttributePK");

            migrationBuilder.CreateIndex(
                name: "IX_SabotageCardAttributeMods_Code",
                table: "SabotageCardAttributeMods",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SabotageCardAttributeMods_CreatedBy",
                table: "SabotageCardAttributeMods",
                column: "CreatedBy");

            migrationBuilder.CreateIndex(
                name: "IX_SabotageCardAttributeMods_SabotageCardPK_AttributePK_ModType",
                table: "SabotageCardAttributeMods",
                columns: new[] { "SabotageCardPK", "AttributePK", "ModType" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SabotageCardAttributeMods_UpdatedBy",
                table: "SabotageCardAttributeMods",
                column: "UpdatedBy");

            migrationBuilder.AddForeignKey(
                name: "FK_PlayerCosmetics_Cosmetics_CosmeticPK",
                table: "PlayerCosmetics",
                column: "CosmeticPK",
                principalTable: "Cosmetics",
                principalColumn: "PK",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_PlayerIngredients_Ingredients_IngredientPK",
                table: "PlayerIngredients",
                column: "IngredientPK",
                principalTable: "Ingredients",
                principalColumn: "PK",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_PlayerCosmetics_Cosmetics_CosmeticPK",
                table: "PlayerCosmetics");

            migrationBuilder.DropForeignKey(
                name: "FK_PlayerIngredients_Ingredients_IngredientPK",
                table: "PlayerIngredients");

            migrationBuilder.DropTable(
                name: "Cosmetics");

            migrationBuilder.DropTable(
                name: "MenuRecipeIngredients");

            migrationBuilder.DropTable(
                name: "Notifications");

            migrationBuilder.DropTable(
                name: "PlayerAttributes");

            migrationBuilder.DropTable(
                name: "Policies");

            migrationBuilder.DropTable(
                name: "RunCardInstances");

            migrationBuilder.DropTable(
                name: "SabotageCardAttributeMods");

            migrationBuilder.DropTable(
                name: "Ingredients");

            migrationBuilder.DropTable(
                name: "MenuRecipes");

            migrationBuilder.DropTable(
                name: "Attributes");

            migrationBuilder.DropIndex(
                name: "IX_Users_Email",
                table: "Users");

            migrationBuilder.DropIndex(
                name: "IX_PlayerIngredients_IngredientPK",
                table: "PlayerIngredients");

            migrationBuilder.DropIndex(
                name: "IX_PlayerIngredients_PlayerPK_IngredientPK",
                table: "PlayerIngredients");

            migrationBuilder.DropIndex(
                name: "IX_PlayerCosmetics_CosmeticPK",
                table: "PlayerCosmetics");

            migrationBuilder.DropColumn(
                name: "DeviceId",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "Diamonds",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "IsMember",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "LastEnergyRecoveryAt",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "PinHash",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "PolicyAcceptedAt",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "PolicyVersion",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "BackgroundUrl",
                table: "Stages");

            migrationBuilder.DropColumn(
                name: "ImageUrl",
                table: "SabotageCards");

            migrationBuilder.DropColumn(
                name: "IngredientPK",
                table: "PlayerIngredients");

            migrationBuilder.DropColumn(
                name: "CosmeticPK",
                table: "PlayerCosmetics");

            migrationBuilder.AddColumn<string>(
                name: "ImageUrl",
                table: "PlayerIngredients",
                type: "text",
                nullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "ClaimedDays",
                table: "PlayerDailyRewards",
                type: "text",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "jsonb");

            migrationBuilder.CreateIndex(
                name: "IX_PlayerIngredients_PlayerPK_ItemKey",
                table: "PlayerIngredients",
                columns: new[] { "PlayerPK", "ItemKey" },
                unique: true);
        }
    }
}
