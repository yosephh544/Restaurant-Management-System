using Microsoft.EntityFrameworkCore;
using RestaurantManagement.Implementation.Dtos.Inventory;
using RestaurantManagement.Implementation.Interfaces.Inventory;
using RestaurantManagement.Infrustructure.Common.Exceptions;
using RestaurantManagement.Infrustructure.Data;
using RestaurantManagement.Infrustructure.Enums.Inventory;
using RestaurantManagement.Infrustructure.Models.Inventory;
using RestaurantManagement.Infrustructure.Models.Menu;

namespace RestaurantManagement.Implementation.Services.Inventory;

/// <summary>
/// Menu items may optionally have a recipe of inventory ingredients. Quantities are
/// stored per single menu item in the ingredient's base unit so consumption is a
/// straightforward multiplication by the ordered quantity.
/// </summary>
public class InventoryRecipeService : IInventoryRecipeService
{
    private readonly RestaurantDbContext _db;

    public InventoryRecipeService(RestaurantDbContext db)
    {
        _db = db;
    }

    public async Task<List<MenuItemRecipeDto>> GetRecipesAsync(RecipesQuery query, CancellationToken ct = default)
    {
        var menuItems = _db.MenuItems
            .AsNoTracking()
            .Include(m => m.Category)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var search = query.Search.Trim();
            menuItems = menuItems.Where(m =>
                m.Name.Contains(search) ||
                (m.NameAm != null && m.NameAm.Contains(search)) ||
                (m.SKU != null && m.SKU.Contains(search)));
        }

        var items = await menuItems
            .OrderBy(m => m.Category.DisplayOrder)
            .ThenBy(m => m.Name)
            .ToListAsync(ct);

        var itemIds = items.Select(m => m.Id).ToList();
        var lines = await _db.MenuItemRecipeLines
            .AsNoTracking()
            .Include(l => l.InventoryItem).ThenInclude(i => i.BaseUnit)
            .Where(l => itemIds.Contains(l.MenuItemId))
            .ToListAsync(ct);

        var costs = await LoadKitchenCostsAsync(ct);
        var byMenuItem = lines.ToLookup(l => l.MenuItemId);

        var result = items
            .Select(item => Map(item, byMenuItem[item.Id].ToList(), costs))
            .ToList();

        return query.LinkedOnly ? result.Where(r => r.HasRecipe).ToList() : result;
    }

    public async Task<MenuItemRecipeDto> GetRecipeAsync(Guid menuItemId, CancellationToken ct = default)
    {
        var item = await _db.MenuItems
            .AsNoTracking()
            .Include(m => m.Category)
            .FirstOrDefaultAsync(m => m.Id == menuItemId, ct)
            ?? throw new NotFoundException("MenuItem", menuItemId);

        var lines = await _db.MenuItemRecipeLines
            .AsNoTracking()
            .Include(l => l.InventoryItem).ThenInclude(i => i.BaseUnit)
            .Where(l => l.MenuItemId == menuItemId)
            .ToListAsync(ct);

        var costs = await LoadKitchenCostsAsync(ct);
        return Map(item, lines, costs);
    }

    public async Task<MenuItemRecipeDto> SaveRecipeAsync(
        Guid menuItemId,
        SaveRecipeRequest request,
        CancellationToken ct = default)
    {
        var item = await _db.MenuItems
            .Include(m => m.Category)
            .FirstOrDefaultAsync(m => m.Id == menuItemId, ct)
            ?? throw new NotFoundException("MenuItem", menuItemId);

        var inputs = request.Lines ?? new List<RecipeLineInput>();

        if (inputs.Any(l => l.QuantityInBase <= 0))
            throw new ValidationException("Lines", "Every ingredient quantity must be greater than zero.");

        if (inputs.Select(l => l.InventoryItemId).Distinct().Count() != inputs.Count)
            throw new ValidationException("Lines", "The same ingredient is listed more than once.");

        var inventoryIds = inputs.Select(l => l.InventoryItemId).Distinct().ToList();
        var inventoryItems = await _db.InventoryItems
            .Include(i => i.BaseUnit)
            .Where(i => inventoryIds.Contains(i.Id))
            .ToDictionaryAsync(i => i.Id, i => i, ct);

        if (inventoryItems.Count != inventoryIds.Count)
            throw new ValidationException("Lines", "One of the selected ingredients no longer exists.");

        if (inventoryItems.Values.Any(i => !i.IsActive))
            throw new ValidationException("Lines", "Inactive ingredients cannot be added to a recipe.");

        var existing = await _db.MenuItemRecipeLines
            .Where(l => l.MenuItemId == menuItemId)
            .ToListAsync(ct);
        _db.MenuItemRecipeLines.RemoveRange(existing);

        var now = DateTime.UtcNow;
        foreach (var input in inputs)
        {
            _db.MenuItemRecipeLines.Add(new MenuItemRecipeLine
            {
                Id = Guid.NewGuid(),
                MenuItemId = menuItemId,
                InventoryItemId = input.InventoryItemId,
                QuantityInBase = Math.Round(input.QuantityInBase, 3),
                CreatedAt = now
            });
        }

        item.UpdatedAt = now;
        await _db.SaveChangesAsync(ct);

        var lines = await _db.MenuItemRecipeLines
            .AsNoTracking()
            .Include(l => l.InventoryItem).ThenInclude(i => i.BaseUnit)
            .Where(l => l.MenuItemId == menuItemId)
            .ToListAsync(ct);

        var costs = await LoadKitchenCostsAsync(ct);
        return Map(item, lines, costs);
    }

    private async Task<Dictionary<Guid, decimal>> LoadKitchenCostsAsync(CancellationToken ct)
    {
        var kitchenCode = InventoryLocationCode.Kitchen.ToCode();
        var kitchenId = await _db.InventoryLocations
            .AsNoTracking()
            .Where(l => l.Code == kitchenCode)
            .Select(l => (Guid?)l.Id)
            .FirstOrDefaultAsync(ct);

        if (kitchenId is null)
            return new Dictionary<Guid, decimal>();

        return await _db.InventoryBalances
            .AsNoTracking()
            .Where(b => b.LocationId == kitchenId.Value)
            .ToDictionaryAsync(b => b.ItemId, b => b.AverageCost, ct);
    }

    private static MenuItemRecipeDto Map(
        MenuItem item,
        IReadOnlyCollection<MenuItemRecipeLine> lines,
        IReadOnlyDictionary<Guid, decimal> costs)
    {
        var mapped = lines
            .OrderBy(l => l.InventoryItem?.Name)
            .Select(l =>
            {
                var unitCost = costs.GetValueOrDefault(l.InventoryItemId);
                return new RecipeLineDto
                {
                    InventoryItemId = l.InventoryItemId,
                    ItemName = l.InventoryItem?.Name ?? string.Empty,
                    ItemNameAm = l.InventoryItem?.NameAm,
                    Sku = l.InventoryItem?.Sku,
                    BaseUnitCode = l.InventoryItem?.BaseUnit?.Code ?? string.Empty,
                    QuantityInBase = l.QuantityInBase,
                    UnitCost = unitCost,
                    LineCost = Math.Round(l.QuantityInBase * unitCost, 2)
                };
            })
            .ToList();

        return new MenuItemRecipeDto
        {
            MenuItemId = item.Id,
            MenuItemName = item.Name,
            MenuItemNameAm = item.NameAm,
            CategoryName = item.Category?.Name ?? string.Empty,
            MenuItemPrice = item.UnitPrice,
            HasRecipe = mapped.Count > 0,
            LineCount = mapped.Count,
            EstimatedCost = Math.Round(mapped.Sum(l => l.LineCost), 2),
            Lines = mapped
        };
    }
}
