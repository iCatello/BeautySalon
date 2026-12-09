namespace BeautySalon.Api.Auth;

/// <summary>Nomi dei claim usati internamente dall'API.</summary>
public static class AuthClaims
{
    public const string Email = "email";
    public const string UserId = "uid";
    public const string CustomerId = "customer_id";
    public const string SalonAdmin = "salon_admin";       // valore = SalonId
    public const string OperatorSalon = "operator_salon"; // valore = SalonId
    public const string OperatorId = "operator_id";       // valore = OperatorId
    public const string Resolved = "claims_resolved";     // marcatore anti-doppia-trasformazione
    public const string Inactive = "user_inactive";       // utente disattivato
}

public static class AuthPolicies
{
    /// <summary>Qualsiasi utente con token valido, anche se disattivato (usata solo da /users/sync e /users/me).</summary>
    public const string Authenticated = "AuthenticatedAny";
    public const string AdminOnly = "AdminOnly";
    public const string SalonAdminOrAdmin = "SalonAdminOrAdmin";
    public const string StaffOnly = "StaffOnly";
}

public static class RoleNames
{
    public const string Admin = "Admin";
    public const string SalonAdmin = "SalonAdmin";
    public const string Operator = "Operator";
    public const string Customer = "Customer";
}
