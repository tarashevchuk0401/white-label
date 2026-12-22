namespace WhiteLabel.SharedKernel.Text;

/// <summary>
/// Case-insensitive matching for user-typed identifiers (emails, tenant slugs) is done by
/// normalizing once at write time and once at lookup time — not via a database collation
/// extension. Every write/lookup site for such an identifier must go through this, so the rule
/// lives in exactly one place.
/// </summary>
public static class IdentifierNormalization
{
    public static string ToLookupKey(string value) => value.Trim().ToLowerInvariant();
}
