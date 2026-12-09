namespace RestaurantManagement.Infrustructure.Models.Common;

/// <summary>Marks an entity owned by one branch. The branch resolves its restaurant.</summary>
public interface IBranchScoped
{
    Guid BranchId { get; set; }
}

/// <summary>Marks an entity owned directly by a restaurant (shared across its branches).</summary>
public interface IRestaurantScoped
{
    Guid RestaurantId { get; set; }
}

public abstract class BranchScopedEntity : IBranchScoped
{
    public Guid BranchId { get; set; }
    public Tenancy.Branch? Branch { get; set; }
}

public abstract class RestaurantScopedEntity : IRestaurantScoped
{
    public Guid RestaurantId { get; set; }
    public Tenancy.Restaurant? Restaurant { get; set; }
}
