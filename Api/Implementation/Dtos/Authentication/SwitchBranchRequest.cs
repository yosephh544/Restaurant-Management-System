using System.ComponentModel.DataAnnotations;

namespace RestaurantManagement.Implementation.Dtos.Authentication;

public class SwitchBranchRequest
{
    [Required(ErrorMessage = "BranchId is required.")]
    public Guid BranchId { get; set; }
}
