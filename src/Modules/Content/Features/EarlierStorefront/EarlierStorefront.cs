using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Origin.BuildingBlocks.Http;
using Origin.BuildingBlocks.Messaging;
using Origin.BuildingBlocks.Results;
using Origin.Modules.Content.Domain;
using Origin.Modules.Content.Features.GetStorefront;
using Origin.Modules.Content.Features.PreviewStorefront;
using Origin.Modules.Content.Features.SaveStorefront;
using Origin.Modules.Content.Features.Shared;

namespace Origin.Modules.Content.Features.EarlierStorefront;

// The routes from before templates and hidden parts. Their answers are closed, so a new field would break clients
// that check them. Never add one here. The routes under /draft do the work.

/// <summary>Null fields are possible, because the rules are checked after this is turned into the current content.</summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
[JsonNumberHandling(JsonNumberHandling.Strict)]
internal sealed record EarlierContent(
    [property: JsonRequired] int SchemaVersion,
    [property: JsonRequired] EarlierTheme Theme,
    [property: JsonRequired] EarlierBlock[] Blocks)
{
    /// <summary>Only for content without a template and hidden blocks.</summary>
    public static EarlierContent From(StorefrontContent content) => Convert<EarlierContent>(content);

    public StorefrontContent ToCurrent() => Convert<StorefrontContent>(this);

    private static T Convert<T>(object content) =>
        JsonSerializer.SerializeToElement(content, StorefrontContent.Json).Deserialize<T>(StorefrontContent.Json)!;
}

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
internal sealed record EarlierTheme(
    [property: JsonRequired] string Palette,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] Guid? LogoImageId = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] Guid? BannerImageId = null);

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
[JsonNumberHandling(JsonNumberHandling.Strict)]
internal sealed record EarlierBlock(
    [property: JsonRequired] Guid Id,
    [property: JsonRequired] string Type,
    [property: JsonRequired] int SchemaVersion,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Heading = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Text = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] Guid? ImageId = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? ImageAlt = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] GalleryImage[]? Images = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] Guid[]? ProductIds = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] Guid[]? ChannelIds = null);

/// <param name="Version">The version that the content is based on.</param>
/// <param name="SaveId">Made by the client for each new content. Sending the same save again returns its result.</param>
/// <param name="Content">Replaces the whole draft.</param>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
[JsonNumberHandling(JsonNumberHandling.Strict)]
internal sealed record EarlierSaveRequest(
    [property: JsonRequired] int Version,
    [property: JsonRequired] Guid SaveId,
    [property: JsonRequired] EarlierContent Content);

/// <param name="Version">Send it with the next save. 0 before the first one.</param>
/// <param name="Palettes">The codes that can be chosen.</param>
/// <param name="PublicationStatus">Of the newest request to publish, or null if there was none.</param>
/// <param name="AcknowledgedVersion">The last version that the worker acknowledged. Not permission to show it.</param>
internal sealed record EarlierStorefrontResponse(int Version, EarlierContent Content, IReadOnlyList<string> Palettes,
    string? PublicationStatus, int? AcknowledgedVersion)
{
    public static Result<EarlierStorefrontResponse> From(StorefrontResponse storefront) =>
        storefront.Content.NeedsCurrentFormat
            ? ContentError.FormatNewer()
            : new EarlierStorefrontResponse(storefront.Version, EarlierContent.From(storefront.Content),
                storefront.Palettes, storefront.PublicationStatus, storefront.AcknowledgedVersion);
}

/// <param name="Version">The version of the draft. 0 before the first save.</param>
/// <param name="PublicName">The name that an operator approved.</param>
/// <param name="Blocks">In the order of the page, without hidden and unfinished ones.</param>
/// <param name="Omitted">Products and channels that a shown block holds and that do not qualify now.</param>
internal sealed record EarlierPreviewResponse(int Version, string PublicName, EarlierTheme Theme,
    IReadOnlyList<StorefrontPreviewBlock> Blocks, IReadOnlyList<OmittedReference> Omitted)
{
    public static EarlierPreviewResponse From(StorefrontPreviewResponse preview) => new(preview.Version, preview.PublicName,
        new(preview.Theme.Palette, preview.Theme.LogoImageId, preview.Theme.BannerImageId), preview.Blocks, preview.Omitted);
}

internal static class EarlierStorefrontEndpoints
{
    public static void MapEndpoint(IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("", async (ISender sender, CancellationToken cancellationToken) =>
                ToEarlier(await sender.Send(new GetStorefrontQuery(), cancellationToken)))
            .Produces<EarlierStorefrontResponse>()
            .ProducesProblems(StatusCodes.Status409Conflict, StatusCodes.Status503ServiceUnavailable)
            .WithName("GetStorefront").WithTags("Brand");

        endpoints.MapPut("", async (EarlierSaveRequest request, ISender sender, CancellationToken cancellationToken) =>
                ToEarlier(await sender.Send(new SaveStorefrontCommand(request.Version, request.SaveId,
                    request.Content?.ToCurrent()!, KeepsNewerFormat: true), cancellationToken)))
            .WithMetadata(new RequestSizeLimitAttribute(SaveStorefrontEndpoint.MaxBodyBytes))
            .Produces<EarlierStorefrontResponse>()
            .ProducesProblems(StatusCodes.Status400BadRequest, StatusCodes.Status409Conflict,
                StatusCodes.Status413PayloadTooLarge, StatusCodes.Status503ServiceUnavailable)
            .WithName("SaveStorefront").WithTags("Brand");

        endpoints.MapGet("/preview", async (HttpResponse response, ISender sender, CancellationToken cancellationToken) =>
            {
                response.Headers["X-Robots-Tag"] = "noindex";
                return (await sender.Send(new PreviewStorefrontQuery(), cancellationToken))
                    .ToHttpResult(preview => TypedResults.Ok(EarlierPreviewResponse.From(preview)));
            })
            .Produces<EarlierPreviewResponse>()
            .ProducesProblems(StatusCodes.Status503ServiceUnavailable)
            .WithName("PreviewStorefront").WithTags("Brand");
    }

    private static Microsoft.AspNetCore.Http.IResult ToEarlier(Result<StorefrontResponse> result) =>
        (result.TryGetValue(out var storefront)
            ? EarlierStorefrontResponse.From(storefront)
            : Result<EarlierStorefrontResponse>.Failure(result.Errors)).ToHttpResult(TypedResults.Ok);
}
