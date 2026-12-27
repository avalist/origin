using Microsoft.EntityFrameworkCore;
using Npgsql;
using Origin.WebApi.IntegrationTests.Common;
using Origin.WebApi.IntegrationTests.ReferenceModule.Domain;
using Origin.WebApi.IntegrationTests.ReferenceModule.Infrastructure;

namespace Origin.WebApi.IntegrationTests.Persistence;

public sealed class ConstraintTests(DatabaseFixture database) : DatabaseTest(database)
{
    [Fact]
    public async Task UniqueConstraintRejectsADuplicate()
    {
        await AddAsync(new Item("same", 1));

        await AssertViolationAsync(new Item("same", 2), PostgresErrorCodes.UniqueViolation, "ix_items_name");
    }

    [Fact]
    public Task CheckConstraintRejectsAnInvalidValue() =>
        AssertViolationAsync(new Item("negative", -1), PostgresErrorCodes.CheckViolation, "ck_items_quantity");

    [Fact]
    public async Task ConcurrentUpdateIsRejected()
    {
        await AddAsync(new Item("shared", 1));
        await using var first = ReferenceDbContext.Create(Database.App);
        await using var second = ReferenceDbContext.Create(Database.App);
        var firstItem = await first.Items.SingleAsync(CancellationToken);
        var secondItem = await second.Items.SingleAsync(CancellationToken);

        firstItem.ChangeQuantity(2);
        await first.SaveChangesAsync(CancellationToken);
        secondItem.ChangeQuantity(3);

        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => second.SaveChangesAsync(CancellationToken));
        await using var check = ReferenceDbContext.Create(Database.App);
        Assert.Equal(2, (await check.Items.SingleAsync(CancellationToken)).Quantity);
    }

    private async Task AddAsync(Item item)
    {
        await using var context = ReferenceDbContext.Create(Database.App);
        context.Items.Add(item);
        await context.SaveChangesAsync(CancellationToken);
    }

    private async Task AssertViolationAsync(Item item, string sqlState, string constraint)
    {
        var exception = await Assert.ThrowsAsync<DbUpdateException>(() => AddAsync(item));
        var inner = Assert.IsType<PostgresException>(exception.InnerException);
        Assert.Equal(sqlState, inner.SqlState);
        Assert.Equal(constraint, inner.ConstraintName);
    }
}
