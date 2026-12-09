using System;

namespace Somtumzing.Backend.Api.Models;

public sealed class Ingredient : IGameDataEntity
{
    public Guid PK { get; set; }
    public string Code { get; set; } = string.Empty;
    public DateTimeOffset CreatedDate { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedDate { get; set; } = DateTimeOffset.UtcNow;
    public string Status { get; set; } = "ACTIVE";
    public Guid? CreatedBy { get; set; }
    public Guid? UpdatedBy { get; set; }

    public string ItemKey { get; set; } = string.Empty;  // Unique key like "chili", "lime"
    public string DisplayName { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string ImageUrl { get; set; } = string.Empty;
    public int PricePerUnit { get; set; } = 0;
    public int BaseMaxQuantity { get; set; } = 30;
    public int MaxQuantityPerLevel { get; set; } = 10;
    public int SortOrder { get; set; } = 0;
    public string Category { get; set; } = "basic"; // basic, premium, special
}