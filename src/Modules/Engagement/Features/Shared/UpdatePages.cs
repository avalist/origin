using FluentValidation;
using Origin.BuildingBlocks.Http;
using Origin.Modules.Engagement.Domain;

namespace Origin.Modules.Engagement.Features.Shared;

/// <summary>Pages that continue after the last row of the one before.</summary>
internal static class UpdatePages
{
    public const int Size = 20;

    /// <summary>Null starts with the latest. The request was validated with <see cref="Cursor"/>.</summary>
    public static PageCursor? ReadCursor(string? before) =>
        before is not null && PageCursor.TryRead(before, out var cursor) ? cursor : null;

    /// <summary>One more than the page holds, which shows whether there are older ones.</summary>
    public static IQueryable<BrandUpdate> LatestBefore(this IQueryable<BrandUpdate> updates, PageCursor? before)
    {
        if (before is { } last)
        {
            updates = updates.Where(row => row.PublishedAt < last.OccurredAt
                || (row.PublishedAt == last.OccurredAt && row.Id.CompareTo(last.Id) < 0));
        }
        return updates.OrderByDescending(row => row.PublishedAt).ThenByDescending(row => row.Id).Take(Size + 1);
    }

    public static void Cursor<T>(this IRuleBuilder<T, string?> rule) =>
        rule.Must(before => before is null || PageCursor.TryRead(before, out _))
            .WithErrorCode("cursor_invalid").WithMessage("The cursor is not valid.");
}
