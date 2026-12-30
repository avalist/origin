using System.Reflection;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Origin.BuildingBlocks.Brands;
using Origin.BuildingBlocks.Files;
using Origin.BuildingBlocks.Outbox;
using Origin.Modules.Catalogue.Features.ProductImages;
using Origin.BuildingBlocks.Http;
using Origin.BuildingBlocks.Modules;
using Origin.BuildingBlocks.Persistence;
using Origin.BuildingBlocks.Results;
using Origin.BuildingBlocks.Security;
using Origin.BuildingBlocks.Stages;
using Origin.Modules.Catalogue.Features.CreateProduct;
using Origin.Modules.Catalogue.Features.CreateTaxonomyTerm;
using Origin.Modules.Catalogue.Features.DecideListing;
using Origin.Modules.Catalogue.Features.EditProduct;
using Origin.Modules.Catalogue.Features.GetListing;
using Origin.Modules.Catalogue.Features.GetProduct;
using Origin.Modules.Catalogue.Features.GetProductOptions;
using Origin.Modules.Catalogue.Features.GetReviewedRevision;
using Origin.Modules.Catalogue.Features.GetRevision;
using Origin.Modules.Catalogue.Features.ListListings;
using Origin.Modules.Catalogue.Features.ListProducts;
using Origin.Modules.Catalogue.Features.ListRevisions;
using Origin.Modules.Catalogue.Features.ListTaxonomy;
using Origin.Modules.Catalogue.Features.RecallListing;
using Origin.Modules.Catalogue.Features.SubmitListing;
using Origin.Modules.Catalogue.Features.UpdateTaxonomyTerm;
using Origin.Modules.Catalogue.Features.WithdrawListing;
using Origin.Modules.Catalogue.Features.Shared;
using Origin.Modules.Catalogue.Infrastructure;

namespace Origin.Modules.Catalogue;

public sealed class CatalogueModule : IModule
{
    public Assembly Assembly => typeof(CatalogueModule).Assembly;

    public void Register(IHostApplicationBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.Services.AddModuleDbContext<CatalogueDbContext>(builder.Configuration, CatalogueDbContext.Schema);
        builder.Services.TryAddSingleton(TimeProvider.System);
        builder.Services.AddRecoverySettings();
        builder.Services.AddScoped<ProductAccess>();
        builder.Services.AddScoped<IApprovedProducts, ApprovedProducts>();
        builder.Services.AddProductImages(builder.Configuration);
        builder.Services.AddOutbox<CatalogueDbContext>()
            .AddEventHandler<ReservationExpired, ReservationExpiredHandler, CatalogueDbContext>("expire-product-image")
            .AddEventHandler<ImageRemoved, ImageRemovedHandler, CatalogueDbContext>("delete-product-image");
    }

    public void MapEndpoints(IEndpointRouteBuilder endpoints)
    {
        ArgumentNullException.ThrowIfNull(endpoints);
        if (!endpoints.ServiceProvider.GetRequiredService<IHostEnvironment>().IsDevelopment())
            return;

        var products = endpoints.MapGroup("/brand/products")
            .RequireBrandRight(BrandRights.ProductsManage)
            .ProducesProblems(StatusCodes.Status401Unauthorized, StatusCodes.Status403Forbidden);
        CreateProductEndpoint.MapEndpoint(products);
        EditProductEndpoint.MapEndpoint(products);
        GetProductEndpoint.MapEndpoint(products);
        GetProductOptionsEndpoint.MapEndpoint(products);
        ListProductsEndpoint.MapEndpoint(products);
        ProductImageEndpoints.MapEndpoint(products);
        SubmitListingEndpoint.MapEndpoint(products);
        RecallListingEndpoint.MapEndpoint(products);
        ListRevisionsEndpoint.MapEndpoint(products);
        GetRevisionEndpoint.MapEndpoint(products);

        var listings = endpoints.MapGroup("/admin")
            .ProducesProblems(StatusCodes.Status401Unauthorized, StatusCodes.Status403Forbidden);
        ListListingsEndpoint.MapEndpoint(listings);
        GetListingEndpoint.MapEndpoint(listings);
        GetReviewedRevisionEndpoint.MapEndpoint(listings);
        OpenReviewedImageEndpoint.MapEndpoint(listings);
        DecideListingEndpoint.MapEndpoint(listings);
        WithdrawListingEndpoint.MapEndpoint(listings);

        var taxonomy = endpoints.MapGroup("/admin/taxonomy")
            .RequirePermission(Permissions.TaxonomyManage)
            .ProducesProblems(StatusCodes.Status401Unauthorized, StatusCodes.Status403Forbidden)
            .AddEndpointFilter((context, next) =>
                context.HttpContext.RequestServices.GetRequiredService<RecoverySettings>().Hold == RecoveryHold.Off
                    ? next(context)
                    : ValueTask.FromResult<object?>(Result.Failure(
                            Error.Forbidden("recovery_hold", "Taxonomy management is held during recovery."))
                        .ToHttpResult(() => TypedResults.NoContent())));
        ListTaxonomyEndpoint.MapEndpoint(taxonomy);
        CreateTaxonomyTermEndpoint.MapEndpoint(taxonomy);
        UpdateTaxonomyTermEndpoint.MapEndpoint(taxonomy);
    }

    public Task MigrateAsync(string connectionString, CancellationToken cancellationToken) =>
        ModuleDatabase.MigrateAsync<CatalogueDbContext>(
            connectionString, CatalogueDbContext.Schema, options => new(options), cancellationToken);
}
