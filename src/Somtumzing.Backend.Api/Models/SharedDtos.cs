namespace Somtumzing.Backend.Api.Models;

public sealed record MenuRecipeIngredientItem(string ItemKey, int Quantity);

public sealed record MenuRecipeItem(string MenuKey, string Dish, List<MenuRecipeIngredientItem> Ingredients);