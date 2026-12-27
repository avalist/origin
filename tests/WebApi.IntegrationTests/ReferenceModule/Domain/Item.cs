using Origin.BuildingBlocks.Domain;

namespace Origin.WebApi.IntegrationTests.ReferenceModule.Domain;

internal sealed class Item : Entity<Guid>
{
    public Item(string name, int quantity)
    {
        Id = Guid.CreateVersion7();
        Name = name;
        Quantity = quantity;
    }

    public string Name { get; private set; }

    public int Quantity { get; private set; }

    /// <summary>Added by the second migration.</summary>
    public string? Note { get; set; }

    public void ChangeQuantity(int quantity) => Quantity = quantity;
}
