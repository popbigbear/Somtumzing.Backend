namespace Somtumzing.Backend.Api.Models;

public interface IGameDataEntity
{
    Guid PK { get; set; }
    string Code { get; set; }
    DateTimeOffset CreatedDate { get; set; }
    Guid? CreatedBy { get; set; }
    DateTimeOffset UpdatedDate { get; set; }
    Guid? UpdatedBy { get; set; }
    string Status { get; set; }
}

public sealed class GameConfig
{
    public Guid PK { get; set; }
    public DateTimeOffset CreatedDate { get; set; }
    public Guid? CreatedBy { get; set; }
    public DateTimeOffset UpdatedDate { get; set; }
    public Guid? UpdatedBy { get; set; }
    
    public string Version { get; set; } = "1.0.0";
    public int MaxEnergy { get; set; } = 100;
    public int EnergyRegenSeconds { get; set; } = 300;
    public bool DailyRewardEnabled { get; set; } = true;
    public bool MaintenanceMode { get; set; } = false;
    public string[] SupportedPlatforms { get; set; } = ["web", "ios", "android"];
    
    // New game-specific fields
    public string[] Customers { get; set; } = Array.Empty<string>();
    public int RunSeconds { get; set; } = 180;
    public int MaxPerIngredient { get; set; } = 10;
    public int MaxWarnings { get; set; } = 3;
    public int PaotungScansRequired { get; set; } = 3;
    public int TessakitFine { get; set; } = 50;
    public int PaotungChance { get; set; } = 20;
    public int PaotungBonus { get; set; } = 100;
    public int PaotungFailChance { get; set; } = 10;
    public int TessakitChancePerSec { get; set; } = 5;
    public int TessakitWarningSec { get; set; } = 10;

    // Run-screen config
    public int TableCount { get; set; } = 4;
    public int DeliveryOrders { get; set; } = 2;
    public int MaxPowerCards { get; set; } = 2;

    // Dice outcomes config
    public int DiceWinCoins { get; set; } = 25;
    public int DiceLossCoins { get; set; } = -10;
    public bool DiceWinPowerCard { get; set; } = true;

    // Speed card config
    public int SpeedCardDurationSec { get; set; } = 12;
    public int SpeedCardBonusCoins { get; set; } = 10;

    // Delivery tip config
    public int DeliveryTipCoins { get; set; } = 15;

    // Immunity/Flee config
    public int FleeImmunitySec { get; set; } = 6;

    // Pound (minigame) timing config
    public int PoundSecondsBase { get; set; } = 10;
    public int PoundSecondsPerLevel { get; set; } = -1;
    public int PoundSpeedCardReduction { get; set; } = 2;
    public int PoundMortarReduction { get; set; } = 1;

    // Thresholds config
    public int QueueCapacity { get; set; } = 5;
    public int UrgentThreshold { get; set; } = 4;
    public int WarningTimeSec { get; set; } = 10;
    public int UrgentSlotBase { get; set; } = 1;
    public int UrgentSlotIntervalSec { get; set; } = 10;

    // Initial tables config (JSON array)
    public string TablesJson { get; set; } = "[]";

    // Dice rounds config (JSON array)
    public string DiceRoundsJson { get; set; } = "[]";
}

public sealed class CustomerTable : IGameDataEntity
{
    public Guid PK { get; set; }
    public string Code { get; set; } = string.Empty;
    public DateTimeOffset CreatedDate { get; set; }
    public Guid? CreatedBy { get; set; }
    public DateTimeOffset UpdatedDate { get; set; }
    public Guid? UpdatedBy { get; set; }
    public string Status { get; set; } = string.Empty;
    
    public int TableNumber { get; set; }
    public int Capacity { get; set; } = 4;
    public string InitialStatus { get; set; } = "EMPTY"; // EMPTY, OCCUPIED, RESERVED, DIRTY
    public string? AssignedCustomerType { get; set; } // e.g., "REGULAR", "VIP", "PAOTUNG", "TESSAKIT"
    public int? AssignedCustomerId { get; set; }
    public int PositionX { get; set; } = 0;
    public int PositionY { get; set; } = 0;
    public string? Zone { get; set; } // e.g., "INDOOR", "OUTDOOR", "VIP"
    public bool IsActive { get; set; } = true;
    public string? Notes { get; set; }
}

public sealed class GameConstant : IGameDataEntity
{
    public Guid PK { get; set; }
    public string Code { get; set; } = string.Empty;
    public DateTimeOffset CreatedDate { get; set; }
    public Guid? CreatedBy { get; set; }
    public DateTimeOffset UpdatedDate { get; set; }
    public Guid? UpdatedBy { get; set; }
    public string Status { get; set; } = string.Empty;
    
    public string ConstantKey { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty; // DICE, SPEED_CARD, DELIVERY_TIP, IMMUNITY
    public string DisplayName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string ValueJson { get; set; } = "{}"; // JSON value for flexible data
    public int SortOrder { get; set; } = 0;
    public bool IsActive { get; set; } = true;
}

public sealed class EventLeaderboard : IGameDataEntity
{
    public Guid PK { get; set; }
    public string Code { get; set; } = string.Empty;
    public DateTimeOffset CreatedDate { get; set; }
    public Guid? CreatedBy { get; set; }
    public DateTimeOffset UpdatedDate { get; set; }
    public Guid? UpdatedBy { get; set; }
    public string Status { get; set; } = string.Empty;
    public string EventKey { get; set; } = string.Empty;
    public Guid PlayerPK { get; set; }
    public string DisplayName { get; set; } = string.Empty;
    public int Score { get; set; }
}

public sealed class GameEvent : IGameDataEntity
{
    public Guid PK { get; set; }
    public string Code { get; set; } = string.Empty;
    public DateTimeOffset CreatedDate { get; set; }
    public Guid? CreatedBy { get; set; }
    public DateTimeOffset UpdatedDate { get; set; }
    public Guid? UpdatedBy { get; set; }
    public string Status { get; set; } = string.Empty;
    public string EventKey { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public DateTimeOffset StartsAtUtc { get; set; }
    public DateTimeOffset EndsAtUtc { get; set; }
    public string RewardConfig { get; set; } = "{}";
    public string? ImageUrl { get; set; }
}

public sealed class PlayerGameEvent : IGameDataEntity
{
    public Guid PK { get; set; }
    public string Code { get; set; } = string.Empty;
    public DateTimeOffset CreatedDate { get; set; }
    public Guid? CreatedBy { get; set; }
    public DateTimeOffset UpdatedDate { get; set; }
    public Guid? UpdatedBy { get; set; }
    public string Status { get; set; } = string.Empty;
    public Guid PlayerPK { get; set; }
    public string EventKey { get; set; } = string.Empty;
    public int Progress { get; set; }
    public int TargetValue { get; set; }
    public bool IsCompleted { get; set; }
    public bool IsClaimed { get; set; }
}


// เพิ่ม Model สำหรับ Achievements
public sealed class GameAchievement : IGameDataEntity
{
    public Guid PK { get; set; }
    public string Code { get; set; } = string.Empty;
    public DateTimeOffset CreatedDate { get; set; }
    public Guid? CreatedBy { get; set; }
    public DateTimeOffset UpdatedDate { get; set; }
    public Guid? UpdatedBy { get; set; }
    public string Status { get; set; } = string.Empty;
    public string AchievementKey { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int TargetValue { get; set; }
    public int RewardCoins { get; set; }
    public int RewardDiamonds { get; set; }
    public string? ImageUrl { get; set; }
}

// Master ของตกแต่งร้าน (ราคา/สกุลเงินอยู่ที่ตารางนี้ — ห้ามใส่ราคาใน PlayerCosmetics)
public sealed class Cosmetic : IGameDataEntity
{
    public Guid PK { get; set; }
    public string Code { get; set; } = string.Empty;
    public DateTimeOffset CreatedDate { get; set; }
    public Guid? CreatedBy { get; set; }
    public DateTimeOffset UpdatedDate { get; set; }
    public Guid? UpdatedBy { get; set; }
    public string Status { get; set; } = string.Empty;
    public string CosmeticKey { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty; // SKIN, FRAME, EFFECT, ICON, TITLE
    public string CurrencyCode { get; set; } = string.Empty; // COINS, DIAMONDS
    public decimal Price { get; set; }
    public string? Description { get; set; }
    public string? ImageUrl { get; set; }
    public int SortOrder { get; set; }
    public bool IsLimited { get; set; }
    public DateTimeOffset? LimitedUntil { get; set; }
}

public sealed class PlayerCosmetic : IGameDataEntity
{   public Guid PK { get; set; }
    public string Code { get; set; } = string.Empty;
    public DateTimeOffset CreatedDate { get; set; }
    public Guid? CreatedBy { get; set; }
    public DateTimeOffset UpdatedDate { get; set; }
    public Guid? UpdatedBy { get; set; }
    public string Status { get; set; } = string.Empty;
    public Guid PlayerPK { get; set; }
    public Guid? CosmeticPK { get; set; }
    public string CosmeticKey { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public bool Unlocked { get; set; }
    
    // เพิ่ม Property นี้เพื่อให้คอมไพเลอร์รู้จักใน DbContext และ Controller
    public bool IsEquipped { get; set; }
    public string? ImageUrl { get; set; }

    // Navigation
    public Cosmetic? Cosmetic { get; set; }
}

public sealed class PlayerGameAchievement : IGameDataEntity
{
    public Guid PK { get; set; }
    public string Code { get; set; } = string.Empty;
    public DateTimeOffset CreatedDate { get; set; }
    public Guid? CreatedBy { get; set; }
    public DateTimeOffset UpdatedDate { get; set; }
    public Guid? UpdatedBy { get; set; }
    public string Status { get; set; } = string.Empty;
    public Guid PlayerPK { get; set; }
    public string AchievementKey { get; set; } = string.Empty;
    public int Progress { get; set; }
    public bool IsCompleted { get; set; }
    public bool IsClaimed { get; set; }
}

// เพิ่ม Model สำหรับระบบ Daily Rewards
public sealed class PlayerDailyState : IGameDataEntity
{
    public Guid PK { get; set; }
    public string Code { get; set; } = string.Empty;
    public DateTimeOffset CreatedDate { get; set; }
    public Guid? CreatedBy { get; set; }
    public DateTimeOffset UpdatedDate { get; set; }
    public Guid? UpdatedBy { get; set; }
    public string Status { get; set; } = string.Empty;
    public Guid PlayerPK { get; set; }
    public int CurrentStreak { get; set; }
    public DateTimeOffset? LastClaimedDate { get; set; }
    public bool TodayClaimed { get; set; }
    public string ClaimedDays { get; set; } = "[]";
}

public sealed class DailyRewardClaim : IGameDataEntity
{
    public Guid PK { get; set; }
    public string Code { get; set; } = string.Empty;
    public DateTimeOffset CreatedDate { get; set; }
    public Guid? CreatedBy { get; set; }
    public DateTimeOffset UpdatedDate { get; set; }
    public Guid? UpdatedBy { get; set; }
    public string Status { get; set; } = string.Empty;
    public Guid PlayerPK { get; set; }
    public int Day { get; set; }
    public int Coins { get; set; }
    public int Streak { get; set; }
}

public sealed class CodeCounter : IGameDataEntity
{
    public Guid PK { get; set; }
    public string Code { get; set; } = string.Empty;
    public DateTimeOffset CreatedDate { get; set; }
    public Guid? CreatedBy { get; set; }
    public DateTimeOffset UpdatedDate { get; set; }
    public Guid? UpdatedBy { get; set; }
    public string Status { get; set; } = string.Empty;
    public string PeriodYYMM { get; set; } = string.Empty;
    public string TableCode { get; set; } = string.Empty;
    public long NextNumber { get; set; }
}

public sealed class IdempotencyRecord : IGameDataEntity
{
    public Guid PK { get; set; }
    public string Code { get; set; } = string.Empty;
    public DateTimeOffset CreatedDate { get; set; }
    public Guid? CreatedBy { get; set; }
    public DateTimeOffset UpdatedDate { get; set; }
    public Guid? UpdatedBy { get; set; }
    public string Status { get; set; } = string.Empty;
    public Guid? ActorUserPK { get; set; }
    public string Scope { get; set; } = string.Empty;
    public Guid IdempotencyKey { get; set; }
    public string RequestHash { get; set; } = string.Empty;
    public string? ResourceType { get; set; }
    public Guid? ResourcePK { get; set; }
    public short? ResponseStatus { get; set; }
    public string? ResponseBody { get; set; }
    public DateTimeOffset ExpiresDate { get; set; }
}

public sealed class Stage : IGameDataEntity
{
    public Guid PK { get; set; }
    public string Code { get; set; } = string.Empty;
    public DateTimeOffset CreatedDate { get; set; }
    public Guid? CreatedBy { get; set; }
    public DateTimeOffset UpdatedDate { get; set; }
    public Guid? UpdatedBy { get; set; }
    public string Status { get; set; } = string.Empty;
    public string StageKey { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string? BackgroundUrl { get; set; }
    public int SortOrder { get; set; }
    public int RequiredUnlockStars { get; set; }
    public int DefaultConfigVersion { get; set; }
}

public sealed class StageConfig : IGameDataEntity
{
    public Guid PK { get; set; }
    public string Code { get; set; } = string.Empty;
    public DateTimeOffset CreatedDate { get; set; }
    public Guid? CreatedBy { get; set; }
    public DateTimeOffset UpdatedDate { get; set; }
    public Guid? UpdatedBy { get; set; }
    public string Status { get; set; } = string.Empty;
    public Guid StagePK { get; set; }
    public int ConfigVersion { get; set; }
    public string RulesetKey { get; set; } = string.Empty;
    public int DurationSeconds { get; set; }
    public decimal? TargetSalesAmount { get; set; }
    public int MaxTableCapacity { get; set; }
    public int DeliveryQueueLimit { get; set; }
    public decimal? RawMaterialCostRate { get; set; }
    public string ChaosConfig { get; set; } = "{}";
    public int GameType { get; set; } = 1;
    public DateTimeOffset? PublishedDate { get; set; }
}

public sealed class PlayerStageProgress : IGameDataEntity
{
    public Guid PK { get; set; }
    public string Code { get; set; } = string.Empty;
    public DateTimeOffset CreatedDate { get; set; }
    public Guid? CreatedBy { get; set; }
    public DateTimeOffset UpdatedDate { get; set; }
    public Guid? UpdatedBy { get; set; }
    public string Status { get; set; } = string.Empty;
    public Guid UserPK { get; set; }
    public Guid StagePK { get; set; }
    public int BestStars { get; set; }
    public int TotalStars { get; set; }
    public decimal BestNetProfit { get; set; }
    public DateTimeOffset? FirstCompletedDate { get; set; }
    public DateTimeOffset? LastPlayedDate { get; set; }
}

public sealed class GameSession : IGameDataEntity
{
    public Guid PK { get; set; }
    public string Code { get; set; } = string.Empty;
    public DateTimeOffset CreatedDate { get; set; }
    public Guid? CreatedBy { get; set; }
    public DateTimeOffset UpdatedDate { get; set; }
    public Guid? UpdatedBy { get; set; }
    public string Status { get; set; } = string.Empty;
    public Guid UserPK { get; set; }
    public Guid StagePK { get; set; }
    public int ConfigVersion { get; set; }
    public string RulesetKey { get; set; } = string.Empty;
    public string SessionType { get; set; } = string.Empty;
    public DateTimeOffset StartedDate { get; set; }
    public DateTimeOffset ExpectedEndDate { get; set; }
    public DateTimeOffset? EndedDate { get; set; }
    public DateTimeOffset? SettledDate { get; set; }
    public byte[]? ServerSeed { get; set; }
    public long SessionVersion { get; set; }
    public decimal? GrossRevenue { get; set; }
    public decimal? NetProfit { get; set; }
    public int? EarnedStars { get; set; }
    public decimal? DailyRating { get; set; }
}

public sealed class GameOrder : IGameDataEntity
{
    public Guid PK { get; set; }
    public string Code { get; set; } = string.Empty;
    public DateTimeOffset CreatedDate { get; set; }
    public Guid? CreatedBy { get; set; }
    public DateTimeOffset UpdatedDate { get; set; }
    public Guid? UpdatedBy { get; set; }
    public string Status { get; set; } = string.Empty;
    public Guid SessionPK { get; set; }
    public int OrderSequence { get; set; }
    public string OrderType { get; set; } = string.Empty;
    public string MenuCode { get; set; } = string.Empty;
    public string RequestedTaste { get; set; } = "{}";
    public DateTimeOffset SpawnedDate { get; set; }
    public DateTimeOffset? PatienceDeadlineDate { get; set; }
    public DateTimeOffset? ResolvedDate { get; set; }
    public string PaymentMethod { get; set; } = string.Empty;
    public bool IsDelivery { get; set; }
}

public sealed class OrderResult : IGameDataEntity
{
    public Guid PK { get; set; }
    public string Code { get; set; } = string.Empty;
    public DateTimeOffset CreatedDate { get; set; }
    public Guid? CreatedBy { get; set; }
    public DateTimeOffset UpdatedDate { get; set; }
    public Guid? UpdatedBy { get; set; }
    public string Status { get; set; } = string.Empty;
    public Guid OrderPK { get; set; }
    public string PreparedTaste { get; set; } = "{}";
    public decimal BasePrice { get; set; }
    public decimal AccuracyBonus { get; set; }
    public decimal DeviationPenalty { get; set; }
    public decimal PaymentMultiplier { get; set; }
    public decimal DeliveryMultiplier { get; set; }
    public decimal FinalRevenue { get; set; }
    public decimal SatisfactionScore { get; set; }
    public int EarnedStars { get; set; }
    public string CalculationVersion { get; set; } = string.Empty;
}

public sealed class Wallet : IGameDataEntity
{
    public Guid PK { get; set; }
    public string Code { get; set; } = string.Empty;
    public DateTimeOffset CreatedDate { get; set; }
    public Guid? CreatedBy { get; set; }
    public DateTimeOffset UpdatedDate { get; set; }
    public Guid? UpdatedBy { get; set; }
    public string Status { get; set; } = string.Empty;
    public Guid UserPK { get; set; }
    public string CurrencyCode { get; set; } = string.Empty;
    public decimal Balance { get; set; }
}

public sealed class WalletTransaction : IGameDataEntity
{
    public Guid PK { get; set; }
    public string Code { get; set; } = string.Empty;
    public DateTimeOffset CreatedDate { get; set; }
    public Guid? CreatedBy { get; set; }
    public DateTimeOffset UpdatedDate { get; set; }
    public Guid? UpdatedBy { get; set; }
    public string Status { get; set; } = string.Empty;
    public Guid WalletPK { get; set; }
    public string TransactionType { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public decimal BalanceAfter { get; set; }
    public string? ReferenceType { get; set; }
    public Guid? ReferencePK { get; set; }
    public string? ReferenceCode { get; set; }
    public string? Description { get; set; }
    public Guid? ReversalOfPK { get; set; }
}

public sealed class Upgrade : IGameDataEntity
{
    public Guid PK { get; set; }
    public string Code { get; set; } = string.Empty;
    public DateTimeOffset CreatedDate { get; set; }
    public Guid? CreatedBy { get; set; }
    public DateTimeOffset UpdatedDate { get; set; }
    public Guid? UpdatedBy { get; set; }
    public string Status { get; set; } = string.Empty;
    public string UpgradeKey { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public string CurrencyCode { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public decimal CoinPrice { get; set; }
    public decimal DiamondPrice { get; set; }
    public int MaxLevel { get; set; }
    public string EffectConfig { get; set; } = "{}";
    
    // เพิ่ม Property นี้เพื่อให้ตรงกับคอลัมน์ description ในตาราง Upgrades
    public string? Description { get; set; } 
    public string? ImageUrl { get; set; }
}

// เพิ่มคลาส PlayerUpgrade กลับเข้าไปให้ตรงกับ DDL จริงของตาราง PlayerUpgrades
public sealed class PlayerUpgrade : IGameDataEntity
{
    public Guid PK { get; set; }
    public string Code { get; set; } = string.Empty;
    public DateTimeOffset CreatedDate { get; set; }
    public Guid? CreatedBy { get; set; }
    public DateTimeOffset UpdatedDate { get; set; }
    public Guid? UpdatedBy { get; set; }
    public string Status { get; set; } = string.Empty;
    
    public Guid PlayerPK { get; set; }
    public Guid UpgradePK { get; set; }
    public int Level { get; set; }
    public DateTimeOffset? PurchasedDate { get; set; }

    // Navigation Property สำหรับ JOIN ตาราง Upgrades
    public Upgrade? Upgrade { get; set; }
}

public sealed class ChaosEventDefinition : IGameDataEntity
{
    public Guid PK { get; set; }
    public string Code { get; set; } = string.Empty;
    public DateTimeOffset CreatedDate { get; set; }
    public Guid? CreatedBy { get; set; }
    public DateTimeOffset UpdatedDate { get; set; }
    public Guid? UpdatedBy { get; set; }
    public string Status { get; set; } = string.Empty;
    public string EventKey { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string TriggerConfig { get; set; } = "{}";
    public decimal? ResponseWindowSeconds { get; set; }
    public string AllowedActions { get; set; } = "[]";
    public string FailureEffects { get; set; } = "{}";
    public string ActiveEffects { get; set; } = "{}";
    public string RulesetKey { get; set; } = string.Empty;
}

public sealed class ChaosEventInstance : IGameDataEntity
{
    public Guid PK { get; set; }
    public string Code { get; set; } = string.Empty;
    public DateTimeOffset CreatedDate { get; set; }
    public Guid? CreatedBy { get; set; }
    public DateTimeOffset UpdatedDate { get; set; }
    public Guid? UpdatedBy { get; set; }
    public string Status { get; set; } = string.Empty;
    public Guid SessionPK { get; set; }
    public Guid DefinitionPK { get; set; }
    public int EventSequence { get; set; }
    public DateTimeOffset TriggeredDate { get; set; }
    public DateTimeOffset? RespondByDate { get; set; }
    public DateTimeOffset? ResolvedDate { get; set; }
    public Guid? ResolvedByUserPK { get; set; }
    public string? ActionCode { get; set; }
    public string? ResultCode { get; set; }
    public string EffectSnapshot { get; set; } = "{}";
    public string SourceType { get; set; } = string.Empty;
    public string? SourceCode { get; set; }
}

public sealed class Challenge : IGameDataEntity
{
    public Guid PK { get; set; }
    public string Code { get; set; } = string.Empty;
    public DateTimeOffset CreatedDate { get; set; }
    public Guid? CreatedBy { get; set; }
    public DateTimeOffset UpdatedDate { get; set; }
    public Guid? UpdatedBy { get; set; }
    public string Status { get; set; } = string.Empty;
    public string ChallengeKey { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public Guid StagePK { get; set; }
    public int ConfigVersion { get; set; }
    public string RulesetKey { get; set; } = string.Empty;
    public DateTimeOffset StartsDate { get; set; }
    public DateTimeOffset EndsDate { get; set; }
    public int? AttemptLimit { get; set; }
    public string RewardConfig { get; set; } = "{}";
}

public sealed class ChallengeRun : IGameDataEntity
{
    public Guid PK { get; set; }
    public string Code { get; set; } = string.Empty;
    public DateTimeOffset CreatedDate { get; set; }
    public Guid? CreatedBy { get; set; }
    public DateTimeOffset UpdatedDate { get; set; }
    public Guid? UpdatedBy { get; set; }
    public string Status { get; set; } = string.Empty;
    public Guid ChallengePK { get; set; }
    public Guid UserPK { get; set; }
    public int RunSequence { get; set; }
    public DateTimeOffset StartedDate { get; set; }
    public DateTimeOffset ExpiresDate { get; set; }
    public DateTimeOffset? SubmittedDate { get; set; }
    public DateTimeOffset? ValidatedDate { get; set; }
    public string RunTicketHash { get; set; } = string.Empty;
    public string? EventEvidence { get; set; }
    public decimal? CalculatedScore { get; set; }
    public decimal? CalculatedNetProfit { get; set; }
    public int? CalculatedStars { get; set; }
    public string? ValidationCode { get; set; }
    public int? RankSnapshot { get; set; }
}

public sealed class GameMatch : IGameDataEntity
{
    public Guid PK { get; set; }
    public string Code { get; set; } = string.Empty;
    public DateTimeOffset CreatedDate { get; set; }
    public Guid? CreatedBy { get; set; }
    public DateTimeOffset UpdatedDate { get; set; }
    public Guid? UpdatedBy { get; set; }
    public string Status { get; set; } = string.Empty;
    public string Mode { get; set; } = string.Empty;
    public string RulesetKey { get; set; } = string.Empty;
    public string SeedHash { get; set; } = string.Empty;
    public DateTimeOffset? StartedDate { get; set; }
    public DateTimeOffset? ExpectedEndDate { get; set; }
    public DateTimeOffset? CompletedDate { get; set; }
    public short? WinnerTeam { get; set; }
    public string? ResultCode { get; set; }
    public long Version { get; set; }
}

public sealed class MatchParticipant : IGameDataEntity
{
    public Guid PK { get; set; }
    public string Code { get; set; } = string.Empty;
    public DateTimeOffset CreatedDate { get; set; }
    public Guid? CreatedBy { get; set; }
    public DateTimeOffset UpdatedDate { get; set; }
    public Guid? UpdatedBy { get; set; }
    public string Status { get; set; } = string.Empty;
    public Guid MatchPK { get; set; }
    public Guid UserPK { get; set; }
    public short TeamNumber { get; set; }
    public int? RatingBefore { get; set; }
    public int? RatingAfter { get; set; }
    public DateTimeOffset JoinedDate { get; set; }
    public DateTimeOffset? DisconnectedDate { get; set; }
    public string? DeckSnapshot { get; set; }
    public string? DefenseCardCode { get; set; }
}

public sealed class MatchAction : IGameDataEntity
{
    public Guid PK { get; set; }
    public string Code { get; set; } = string.Empty;
    public DateTimeOffset CreatedDate { get; set; }
    public Guid? CreatedBy { get; set; }
    public DateTimeOffset UpdatedDate { get; set; }
    public Guid? UpdatedBy { get; set; }
    public string Status { get; set; } = string.Empty;
    public Guid MatchPK { get; set; }
    public Guid ParticipantPK { get; set; }
    public long SequenceNumber { get; set; }
    public string ActionCode { get; set; } = string.Empty;
    public string? TargetCode { get; set; }
    public string ActionData { get; set; } = "{}";
    public DateTimeOffset ServerReceivedDate { get; set; }
    public DateTimeOffset? ClientOccurredDate { get; set; }
    public bool Accepted { get; set; }
    public string? RejectCode { get; set; }
    public long MatchVersion { get; set; }
}

public sealed class MatchResult : IGameDataEntity
{
    public Guid PK { get; set; }
    public string Code { get; set; } = string.Empty;
    public DateTimeOffset CreatedDate { get; set; }
    public Guid? CreatedBy { get; set; }
    public DateTimeOffset UpdatedDate { get; set; }
    public Guid? UpdatedBy { get; set; }
    public string Status { get; set; } = string.Empty;
    public Guid MatchPK { get; set; }
    public Guid ParticipantPK { get; set; }
    public short TeamNumber { get; set; }
    public decimal GrossRevenue { get; set; }
    public decimal NetProfit { get; set; }
    public int EarnedStars { get; set; }
    public string Outcome { get; set; } = string.Empty;
    public int? RatingChange { get; set; }
    public DateTimeOffset FinalizedDate { get; set; }
}

public sealed class SabotageCard : IGameDataEntity
{
    public Guid PK { get; set; }
    public string Code { get; set; } = string.Empty;
    public DateTimeOffset CreatedDate { get; set; }
    public Guid? CreatedBy { get; set; }
    public DateTimeOffset UpdatedDate { get; set; }
    public Guid? UpdatedBy { get; set; }
    public string Status { get; set; } = string.Empty;
    public string CardKey { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string Kind { get; set; } = string.Empty;
    public short? Tier { get; set; }
    public decimal EnergyCostPct { get; set; }
    public decimal EffectDurationSeconds { get; set; }
    public decimal CoinPrice { get; set; }
    public decimal DiamondPrice { get; set; }
    public string? CounterActionCode { get; set; }
    public string EffectConfig { get; set; } = "{}";
    public string RulesetKey { get; set; } = string.Empty;
    public string? ImageUrl { get; set; }
}

public sealed class PlayerLoadout : IGameDataEntity
{
    public Guid PK { get; set; }
    public string Code { get; set; } = string.Empty;
    public DateTimeOffset CreatedDate { get; set; }
    public Guid? CreatedBy { get; set; }
    public DateTimeOffset UpdatedDate { get; set; }
    public Guid? UpdatedBy { get; set; }
    public string Status { get; set; } = string.Empty;
    public Guid UserPK { get; set; }
    public string RulesetKey { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public bool IsDefault { get; set; }
}

public sealed class PlayerLoadoutCard : IGameDataEntity
{
    public Guid PK { get; set; }
    public string Code { get; set; } = string.Empty;
    public DateTimeOffset CreatedDate { get; set; }
    public Guid? CreatedBy { get; set; }
    public DateTimeOffset UpdatedDate { get; set; }
    public Guid? UpdatedBy { get; set; }
    public string Status { get; set; } = string.Empty;
    public Guid LoadoutPK { get; set; }
    public Guid CardPK { get; set; }
    public string SlotType { get; set; } = string.Empty;
    public short SlotNumber { get; set; }
}

public sealed class PlayerMission : IGameDataEntity
{
    public Guid PK { get; set; }
    public string Code { get; set; } = string.Empty;
    public DateTimeOffset CreatedDate { get; set; }
    public Guid? CreatedBy { get; set; }
    public DateTimeOffset UpdatedDate { get; set; }
    public Guid? UpdatedBy { get; set; }
    public string Status { get; set; } = string.Empty;
    public Guid PlayerPK { get; set; }
    public string MissionKey { get; set; } = string.Empty;
    public int Progress { get; set; }
    public int TargetValue { get; set; }
    
    // เพิ่ม Properties เหล่านี้เพื่อให้ตรงกับการใช้งานใน Controller
    public bool IsCompleted { get; set; }
    public bool IsClaimed { get; set; }
}

// เพิ่ม Master Model สำหรับตาราง Missions
public sealed class Mission : IGameDataEntity
{
    public Guid PK { get; set; }
    public string Code { get; set; } = string.Empty;
    public DateTimeOffset CreatedDate { get; set; }
    public Guid? CreatedBy { get; set; }
    public DateTimeOffset UpdatedDate { get; set; }
    public Guid? UpdatedBy { get; set; }
    public string Status { get; set; } = string.Empty;
    public string MissionKey { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int RewardCoins { get; set; }
    public string? ImageUrl { get; set; }
}

public sealed class MatchSabotageEvent : IGameDataEntity
{
    public Guid PK { get; set; }
    public string Code { get; set; } = string.Empty;
    public DateTimeOffset CreatedDate { get; set; }
    public Guid? CreatedBy { get; set; }
    public DateTimeOffset UpdatedDate { get; set; }
    public Guid? UpdatedBy { get; set; }
    public string Status { get; set; } = string.Empty;
    public Guid MatchPK { get; set; }
    public Guid SourceParticipantPK { get; set; }
    public Guid TargetParticipantPK { get; set; }
    public Guid CardPK { get; set; }
    public long EventSequence { get; set; }
    public DateTimeOffset TriggeredDate { get; set; }
    public DateTimeOffset? RespondByDate { get; set; }
    public DateTimeOffset? ResolvedDate { get; set; }
    public string? CounterActionCode { get; set; }
    public string? ResultCode { get; set; }
    public decimal EnergySpentPct { get; set; }
    public string EffectSnapshot { get; set; } = "{}";
    public DateTimeOffset? ImmunityUntilDate { get; set; }
}

public sealed class MenuRecipe : IGameDataEntity
{
    public Guid PK { get; set; }
    public string Code { get; set; } = string.Empty;
    public DateTimeOffset CreatedDate { get; set; }
    public Guid? CreatedBy { get; set; }
    public DateTimeOffset UpdatedDate { get; set; }
    public Guid? UpdatedBy { get; set; }
    public string Status { get; set; } = string.Empty;
    public string MenuKey { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public int SortOrder { get; set; }
    public bool IsActive { get; set; } = true;
}

public sealed class MenuRecipeIngredient : IGameDataEntity
{
    public Guid PK { get; set; }
    public string Code { get; set; } = string.Empty;
    public DateTimeOffset CreatedDate { get; set; }
    public Guid? CreatedBy { get; set; }
    public DateTimeOffset UpdatedDate { get; set; }
    public Guid? UpdatedBy { get; set; }
    public string Status { get; set; } = string.Empty;
    public Guid MenuRecipePK { get; set; }
    public Guid IngredientPK { get; set; }
    public string ItemKey { get; set; } = string.Empty;
    public int Quantity { get; set; }
}

public sealed class StageMenuRecipe : IGameDataEntity
{
    public Guid PK { get; set; }
    public string Code { get; set; } = string.Empty;
    public DateTimeOffset CreatedDate { get; set; }
    public Guid? CreatedBy { get; set; }
    public DateTimeOffset UpdatedDate { get; set; }
    public Guid? UpdatedBy { get; set; }
    public string Status { get; set; } = string.Empty;
    public Guid StagePK { get; set; }
    public Guid MenuRecipePK { get; set; }
    public int SortOrder { get; set; }
    public bool IsActive { get; set; } = true;
}

public sealed class Notification : IGameDataEntity
{
    public Guid PK { get; set; }
    public string Code { get; set; } = string.Empty;
    public DateTimeOffset CreatedDate { get; set; }
    public Guid? CreatedBy { get; set; }
    public DateTimeOffset UpdatedDate { get; set; }
    public Guid? UpdatedBy { get; set; }
    public string Status { get; set; } = string.Empty;
    public Guid PlayerPK { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Kind { get; set; } = string.Empty;
    public bool Read { get; set; }

    // การส่งแบบกำหนดเวลา/แบ่งกลุ่มจากหน้า Admin (null = ส่งทันที/แจ้งเตือนระบบเดิม)
    public DateTimeOffset? ScheduledAtUtc { get; set; }
    public string? TargetAudience { get; set; } // ALL | GUEST | MEMBER
    public int? MinLevel { get; set; }
    public int? MaxLevel { get; set; }
    public Guid? CampaignId { get; set; }
}

public sealed class PolicyDocument : IGameDataEntity
{
    public Guid PK { get; set; }
    public string Code { get; set; } = string.Empty;
    public DateTimeOffset CreatedDate { get; set; }
    public Guid? CreatedBy { get; set; }
    public DateTimeOffset UpdatedDate { get; set; }
    public Guid? UpdatedBy { get; set; }
    public string Status { get; set; } = string.Empty; // DRAFT | PUBLISHED | RETIRED

    public string PolicyKey { get; set; } = string.Empty; // TERMS_OF_SERVICE | PRIVACY_POLICY | ...
    public string Title { get; set; } = string.Empty;
    public string Version { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public DateTimeOffset EffectiveFromUtc { get; set; }
    public DateTimeOffset? EffectiveToUtc { get; set; }
    public DateTimeOffset? PublishedDate { get; set; }
    public int SortOrder { get; set; }
}

public sealed class AttributeDefinition : IGameDataEntity
{
    public Guid PK { get; set; }
    public string Code { get; set; } = string.Empty;
    public DateTimeOffset CreatedDate { get; set; }
    public Guid? CreatedBy { get; set; }
    public DateTimeOffset UpdatedDate { get; set; }
    public Guid? UpdatedBy { get; set; }
    public string Status { get; set; } = string.Empty;
    public string AttributeKey { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? ImageUrl { get; set; }
    public string AttributeGroup { get; set; } = string.Empty;
    public string ValueType { get; set; } = string.Empty;
    public decimal BaseValue { get; set; }
    public decimal GrowthPerLevel { get; set; }
    public int MaxLevel { get; set; }
    public decimal MinValue { get; set; }
    public decimal MaxValue { get; set; }
    public decimal LevelUpCost { get; set; }
    public int SortOrder { get; set; }
}

public sealed class PlayerAttribute : IGameDataEntity
{
    public Guid PK { get; set; }
    public string Code { get; set; } = string.Empty;
    public DateTimeOffset CreatedDate { get; set; }
    public Guid? CreatedBy { get; set; }
    public DateTimeOffset UpdatedDate { get; set; }
    public Guid? UpdatedBy { get; set; }
    public string Status { get; set; } = string.Empty;
    public Guid PlayerPK { get; set; }
    public Guid AttributePK { get; set; }
    public string AttributeKey { get; set; } = string.Empty;
    public int Level { get; set; } = 1;

    // Navigation
    public AttributeDefinition? Attribute { get; set; }
}

public sealed class SabotageCardAttributeMod : IGameDataEntity
{
    public Guid PK { get; set; }
    public string Code { get; set; } = string.Empty;
    public DateTimeOffset CreatedDate { get; set; }
    public Guid? CreatedBy { get; set; }
    public DateTimeOffset UpdatedDate { get; set; }
    public Guid? UpdatedBy { get; set; }
    public string Status { get; set; } = string.Empty;
    public Guid SabotageCardPK { get; set; }
    public Guid AttributePK { get; set; }
    public string AttributeKey { get; set; } = string.Empty;
    public string ModType { get; set; } = string.Empty;
    public decimal Value { get; set; }
}

public sealed class RunCardInstance : IGameDataEntity
{
    public Guid PK { get; set; }
    public string Code { get; set; } = string.Empty;
    public DateTimeOffset CreatedDate { get; set; }
    public Guid? CreatedBy { get; set; }
    public DateTimeOffset UpdatedDate { get; set; }
    public Guid? UpdatedBy { get; set; }
    public string Status { get; set; } = string.Empty;
    public Guid SessionPK { get; set; }
    public Guid SabotageCardPK { get; set; }
    public Guid PlayedByUserPK { get; set; }
    public DateTimeOffset PlayedAt { get; set; }
    public DateTimeOffset? ExpiresAt { get; set; }
    public string EffectSnapshot { get; set; } = "{}";
}


