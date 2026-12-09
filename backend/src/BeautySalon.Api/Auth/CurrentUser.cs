namespace BeautySalon.Api.Auth;

using System.Security.Claims;
using BeautySalon.Application.Common.Interfaces;

public class CurrentUser : ICurrentUser
{
    private readonly IHttpContextAccessor _accessor;

    public CurrentUser(IHttpContextAccessor accessor)
    {
        _accessor = accessor;
    }

    private ClaimsPrincipal? Principal => _accessor.HttpContext?.User;

    public bool IsAuthenticated => Principal?.Identity?.IsAuthenticated == true;

    public string? Email =>
        (Principal?.FindFirst(AuthClaims.Email)?.Value ?? Principal?.FindFirst(ClaimTypes.Email)?.Value)
        ?.Trim().ToLowerInvariant();

    public Guid? UserId => ParseSingle(AuthClaims.UserId);
    public Guid? CustomerId => ParseSingle(AuthClaims.CustomerId);

    public bool IsAdmin => Principal?.IsInRole(RoleNames.Admin) == true;

    public IReadOnlyCollection<Guid> SalonAdminSalonIds =>
        UserClaimsTransformation.ParseGuids(Principal, AuthClaims.SalonAdmin);

    public IReadOnlyCollection<Guid> OperatorSalonIds =>
        UserClaimsTransformation.ParseGuids(Principal, AuthClaims.OperatorSalon);

    public IReadOnlyCollection<Guid> OperatorIds =>
        UserClaimsTransformation.ParseGuids(Principal, AuthClaims.OperatorId);

    public bool IsSalonAdminOf(Guid salonId) =>
        IsAdmin || SalonAdminSalonIds.Contains(salonId);

    public bool IsStaffOf(Guid salonId) =>
        IsSalonAdminOf(salonId) || OperatorSalonIds.Contains(salonId);

    private Guid? ParseSingle(string claimType)
    {
        var value = Principal?.FindFirst(claimType)?.Value;
        return Guid.TryParse(value, out var id) ? id : null;
    }
}
