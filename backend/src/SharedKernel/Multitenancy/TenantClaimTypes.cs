namespace WhiteLabel.SharedKernel.Multitenancy;

/// <summary>Shared between the Identity module (issues the claim) and CurrentTenantService (reads it).</summary>
public static class TenantClaimTypes
{
    public const string TenantId = "tenant_id";
}
