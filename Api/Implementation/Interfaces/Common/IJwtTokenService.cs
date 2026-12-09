using RestaurantManagement.Infrustructure.Models.Identity;

namespace RestaurantManagement.Implementation.Interfaces.Common;

public interface IJwtTokenService
{
    string GenerateAccessToken(User user, Guid? activeBranchId = null);
    string GenerateRefreshToken();
    string HashToken(string token);
}
