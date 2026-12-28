using Liber.Domain.Common;

namespace Liber.Application.Common;

internal static class ConcurrencyExtensions
{
    /// <summary>True when someone else saved the entity after the form was opened.</summary>
    public static bool IsStale(this BaseEntity entity, byte[]? knownVersion) =>
        knownVersion is null || !entity.RowVersion.AsSpan().SequenceEqual(knownVersion);
}
