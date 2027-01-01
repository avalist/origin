namespace Origin.Modules.Campaigns.Domain;

/// <summary>Who may stand in one place of the home page this time.</summary>
internal static class Turns
{
    /// <summary>
    /// The brands in random order, and the campaigns of each brand too. Show the first one that can be shown. Every brand
    /// that has one then has the same chance, however many campaigns it has.
    /// </summary>
    /// <param name="campaigns">Those that share the place.</param>
    /// <param name="random">Decides the order.</param>
    public static IReadOnlyList<Campaign> Order(IEnumerable<Campaign> campaigns, Random random)
    {
        var brands = campaigns.GroupBy(campaign => campaign.BrandId).Select(own => own.ToArray()).ToArray();
        random.Shuffle(brands);
        foreach (var own in brands)
            random.Shuffle(own);
        return [.. brands.SelectMany(own => own)];
    }
}
