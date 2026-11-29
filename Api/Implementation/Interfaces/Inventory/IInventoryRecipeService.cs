using RestaurantManagement.Implementation.Dtos.Inventory;

namespace RestaurantManagement.Implementation.Interfaces.Inventory;

public interface IInventoryRecipeService
{
    Task<List<MenuItemRecipeDto>> GetRecipesAsync(RecipesQuery query, CancellationToken ct = default);
    Task<MenuItemRecipeDto> GetRecipeAsync(Guid menuItemId, CancellationToken ct = default);
    Task<MenuItemRecipeDto> SaveRecipeAsync(Guid menuItemId, SaveRecipeRequest request, CancellationToken ct = default);
}
