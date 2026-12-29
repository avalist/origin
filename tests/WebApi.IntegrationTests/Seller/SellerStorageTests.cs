using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Npgsql;
using Origin.BuildingBlocks.Persistence;
using Origin.Modules.Seller.Infrastructure.Persistence;
using Origin.WebApi.IntegrationTests.Common;

namespace Origin.WebApi.IntegrationTests.Seller;

/// <summary>TF-07-TC03: what the database refuses, whatever the code does.</summary>
public sealed class SellerStorageTests(DatabaseFixture database) : DatabaseTest(database), IAsyncLifetime
{
    private const string BrandId = "BrandId";
    private static readonly Guid BrandA = Guid.CreateVersion7();
    private static readonly Guid BrandB = Guid.CreateVersion7();
    private static readonly Guid Account = Guid.CreateVersion7();

    async ValueTask IAsyncLifetime.InitializeAsync()
    {
        await InitializeAsync();
        foreach (var brand in (Guid[])[BrandA, BrandB])
            await ExecuteAsync(Brand(brand, "Synthetic brand", "{coffee}"));
    }

    [Fact]
    public Task AnUnknownCategoryIsRefused() =>
        RefusedAsync(Brand(Guid.CreateVersion7(), "Brand", "{wine}"), PostgresErrorCodes.CheckViolation, "ck_brands_categories");

    [Fact]
    public async Task ABrandHasAtMostOneActiveOwner()
    {
        await ExecuteAsync(Membership(BrandA, Account, "owner"));

        await RefusedAsync(Membership(BrandA, Guid.CreateVersion7(), "owner"),
            PostgresErrorCodes.UniqueViolation, "ix_memberships_active_owner");

        // Ended memberships do not count.
        await ExecuteAsync("UPDATE seller.memberships SET ended_at = now()");
        await ExecuteAsync(Membership(BrandA, Guid.CreateVersion7(), "owner"));
    }

    [Fact]
    public async Task AnAccountHasAtMostOneActiveMembership()
    {
        await ExecuteAsync(Membership(BrandA, Account, "staff"));

        await RefusedAsync(Membership(BrandB, Account, "staff"),
            PostgresErrorCodes.UniqueViolation, "ix_memberships_active_account");
    }

    [Fact]
    public async Task ABrandHasAtMostOneWaitingOwnerInvitationAndOnePerAddress()
    {
        await ExecuteAsync(Invitation(BrandA, "owner", "first@example.test"));

        await RefusedAsync(Invitation(BrandA, "owner", "second@example.test"),
            PostgresErrorCodes.UniqueViolation, "ix_invitations_pending_owner");
        await RefusedAsync(Invitation(BrandA, "staff", "first@example.test"),
            PostgresErrorCodes.UniqueViolation, "ix_invitations_pending_email");

        await ExecuteAsync("UPDATE seller.invitations SET status = 'revoked'");
        await ExecuteAsync(Invitation(BrandA, "owner", "first@example.test"));
    }

    [Fact]
    public async Task ARightCannotBeAttachedToAMembershipOfAnotherBrand()
    {
        var membership = Guid.CreateVersion7();
        await ExecuteAsync(Membership(BrandA, Account, "staff", membership));

        await RefusedAsync(Right(BrandB, membership, "reports.read"), PostgresErrorCodes.ForeignKeyViolation,
            "fk_membership_rights_memberships_brand_id_membership_id");
        await RefusedAsync(Right(BrandA, membership, "team.manage"),
            PostgresErrorCodes.CheckViolation, "ck_membership_rights_right");
        await ExecuteAsync(Right(BrandA, membership, "reports.read"));
    }

    /// <summary>US-009 and US-012: one version at a time, and the earlier ones stay.</summary>
    [Fact]
    public async Task ABrandHasAtMostOneVersionInProgress()
    {
        await ExecuteAsync(Draft(BrandA, 1));
        await RefusedAsync(Draft(BrandA, 2), PostgresErrorCodes.UniqueViolation, "ix_submissions_in_progress");
        // Submitted without the acceptance, person and time.
        await RefusedAsync("UPDATE seller.submissions SET status = 'submitted'",
            PostgresErrorCodes.CheckViolation, "ck_submissions_submitted");

        await ExecuteAsync(Acceptance(BrandA));
        await ExecuteAsync("""
            UPDATE seller.submissions SET status = 'rejected', submitted_at = now(), submitted_by = gen_random_uuid(),
                acceptance_id = (SELECT id FROM seller.agreement_acceptances), decided_at = now(),
                decided_by = gen_random_uuid(), decision_reason = 'Synthetic reason'
            """);
        await RefusedAsync(Draft(BrandA, 1), PostgresErrorCodes.UniqueViolation, "ix_submissions_brand_id_number");
        await ExecuteAsync(Draft(BrandA, 2));
    }

    [Fact]
    public async Task AFileCannotBeADocumentOfAnotherBrand()
    {
        var (submission, file) = (Guid.CreateVersion7(), Guid.CreateVersion7());
        await ExecuteAsync(Draft(BrandA, 1, submission));
        await ExecuteAsync($"""
            INSERT INTO seller.evidence_files (id, brand_id, object_key, content_type, size, sha256, state, account_id, created_at)
            VALUES ('{file}', '{BrandB}', 'synthetic', 'image/png', 1, '', 'uploading', gen_random_uuid(), now())
            """);

        await RefusedAsync(Document(BrandA), PostgresErrorCodes.ForeignKeyViolation,
            "fk_submission_documents_evidence_files_brand_id_file_id");
        await RefusedAsync(Document(BrandB), PostgresErrorCodes.ForeignKeyViolation,
            "fk_submission_documents_submissions_brand_id_submission_id");

        string Document(Guid brand) => $"""
            INSERT INTO seller.submission_documents (brand_id, submission_id, file_id, type, never_expires)
            VALUES ('{brand}', '{submission}', '{file}', 'identity', false)
            """;
    }

    [Fact]
    public async Task AChannelHasAtMostOneCheckInProgress()
    {
        var channel = Guid.CreateVersion7();
        await ExecuteAsync($"""
            INSERT INTO seller.channels (id, brand_id, type, address, address_version, created_at)
            VALUES ('{channel}', '{BrandA}', 'website', 'https://brand.example.test/', 1, now())
            """);
        await ExecuteAsync(Check());

        await RefusedAsync(Check(), PostgresErrorCodes.UniqueViolation, "ix_channel_checks_in_progress");
        await RefusedAsync("UPDATE seller.channel_checks SET status = 'verified', submitted_at = now()",
            PostgresErrorCodes.CheckViolation, "ck_channel_checks_decided");

        await ExecuteAsync("UPDATE seller.channel_checks SET status = 'cancelled'");
        await ExecuteAsync(Check());

        string Check() => $"""
            INSERT INTO seller.channel_checks (id, brand_id, channel_id, address_version, code, status, created_at)
            VALUES (gen_random_uuid(), '{BrandA}', '{channel}', 1, 'CC-ABCDEFGH', 'open', now())
            """;
    }

    [Fact]
    public void BrandOwnedTablesReferToEachOtherWithTheBrandId()
    {
        using var context = new SellerDbContext(
            ModuleDatabase.CreateOptions<SellerDbContext>(Database.App, SellerDbContext.Schema));
        var owned = context.Model.GetEntityTypes().Where(IsBrandOwned).ToList();

        var references = owned.SelectMany(entity => entity.GetForeignKeys())
            .Where(key => IsBrandOwned(key.PrincipalEntityType)).ToList();

        Assert.NotEmpty(references);
        Assert.All(references, key =>
        {
            Assert.Contains(key.Properties, property => property.Name == BrandId);
            Assert.Contains(key.PrincipalKey.Properties, property => property.Name == BrandId);
        });
        // A new table must be brand-owned, the brand itself or part of the module's outbox.
        Assert.Equal(["OutboxMessage", "HandlerReceipt", "Brand"], context.Model.GetEntityTypes().Except(owned)
            .Select(entity => entity.ClrType.Name).Where(name => name != "AuditRecord")
            .OrderByDescending(name => name, StringComparer.Ordinal));

        static bool IsBrandOwned(IReadOnlyEntityType entity) => entity.FindProperty(BrandId) is not null;
    }

    private static string Brand(Guid id, string name, string categories) => $"""
        INSERT INTO seller.brands (id, name, categories, created_at, version)
        VALUES ('{id}', '{name}', '{categories}', now(), 1)
        """;

    private static string Membership(Guid brand, Guid account, string role, Guid? id = null) => $"""
        INSERT INTO seller.memberships (id, brand_id, account_id, role, started_at, version)
        VALUES ('{id ?? Guid.CreateVersion7()}', '{brand}', '{account}', '{role}', now(), 1)
        """;

    private static string Invitation(Guid brand, string role, string email) => $"""
        INSERT INTO seller.invitations (id, brand_id, role, email, normalized_email, rights, issue_number, token_hash,
            expires_at, status, invited_by, created_at)
        VALUES (gen_random_uuid(), '{brand}', '{role}', '{email}', upper('{email}'), '{"{}"}', 1,
            uuid_send(gen_random_uuid()), now() + interval '7 days', 'pending', gen_random_uuid(), now())
        """;

    private static string Acceptance(Guid brand) => $"""
        INSERT INTO seller.agreement_acceptances (id, brand_id, agreement_version, fingerprint, account_id, accepted_at)
        VALUES (gen_random_uuid(), '{brand}', 1, 'synthetic', gen_random_uuid(), now())
        """;

    private static string Draft(Guid brand, int number, Guid? id = null) => $"""
        INSERT INTO seller.submissions (id, brand_id, number, status, categories, roles, full_address_is_public,
            content_rights_confirmed, checklist_version, version)
        VALUES ('{id ?? Guid.CreateVersion7()}', '{brand}', {number}, 'draft', '{"{}"}', '{"{}"}', false, false, 1, 1)
        """;

    private static string Right(Guid brand, Guid membership, string right) =>
        $"""INSERT INTO seller.membership_rights (brand_id, membership_id, "right") VALUES ('{brand}', '{membership}', '{right}')""";

    private Task ExecuteAsync(string sql) => DatabaseFixture.ExecuteAsync(Database.App, sql);

    private async Task RefusedAsync(string sql, string sqlState, string constraint)
    {
        var exception = await Assert.ThrowsAsync<PostgresException>(() => ExecuteAsync(sql));
        Assert.Equal(sqlState, exception.SqlState);
        Assert.Equal(constraint, exception.ConstraintName);
    }
}
