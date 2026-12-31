using Origin.BuildingBlocks.Results;

namespace Origin.Modules.Seller.Domain;

internal static class BrandCategories
{
    public static IReadOnlyList<string> All { get; } = ["coffee", "tea", "matcha", "craft_chocolate"];
}

internal static class BrandLimits
{
    public const int Name = 120;
}

internal sealed class Brand
{
    private Brand()
    {
    }

    public Guid Id { get; private init; }
    public string Name { get; private set; } = null!;

    /// <summary>One or more of <see cref="BrandCategories.All"/>, in that order.</summary>
    public string[] Categories { get; private set; } = null!;

    public DateTimeOffset CreatedAt { get; private init; }
    public int Version { get; private set; }

    /// <summary>The last day, in Bangkok, on which someone from the brand used the portal. Null if nobody has yet.</summary>
    public DateOnly? LastActiveOn { get; private set; }

    /// <summary>The address of its shop, in the form of <see cref="ShopSlug"/>. Null until the owner chooses it, and then permanent.</summary>
    public string? Slug { get; private set; }

    public static Brand Register(string name, IEnumerable<string> categories, DateTimeOffset now) => new()
    {
        Id = Guid.CreateVersion7(now),
        Name = name.Trim(),
        Categories = Ordered(categories),
        CreatedAt = now,
        Version = 1
    };

    public void Change(string name, IEnumerable<string> categories)
    {
        Name = name.Trim();
        Categories = Ordered(categories);
        Version++;
    }

    /// <summary>Not a change of the brand's details, so the version stays.</summary>
    public void ConfirmActive(DateOnly today) => LastActiveOn = today;

    /// <summary>
    /// Happens once. The same slug again succeeds, so that a repeated request does no harm. Not a change of the brand's
    /// details, so the version stays.
    /// </summary>
    public Result ChooseSlug(string? slug)
    {
        var normalized = ShopSlug.Normalize(slug);
        if (!normalized.TryGetValue(out var chosen))
            return Result.Failure(normalized.Errors);
        if (Slug is not null && Slug != chosen)
            return Result.Failure(ShopAddressError.Fixed());

        Slug = chosen;
        return Result.Success();
    }

    private static string[] Ordered(IEnumerable<string> categories) =>
        [.. BrandCategories.All.Intersect(categories, StringComparer.Ordinal)];
}
