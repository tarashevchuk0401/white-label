namespace WhiteLabel.Modules.Ordering;

/// <summary>
/// Mapped to a native Postgres enum, same pattern as <see cref="WhiteLabel.Modules.Identity.Role"/>
/// — see design.md Decision 3. This change only ever writes <see cref="Submitted"/>; the other
/// values exist for a future change (admin order management, or a user-facing cancel) to use.
/// </summary>
public enum OrderStatus
{
    Submitted,
    InProgress,
    Completed,
    Cancelled,
}
