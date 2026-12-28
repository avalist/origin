using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Origin.BuildingBlocks.Http;

namespace Origin.BuildingBlocks.Stages;

public static class ActivityEndpointExtensions
{
    /// <summary>
    /// Refuses requests unless the whole activity is allowed. If the request is for one brand, call
    /// <see cref="IActivityGate"/> in the handler instead, where the brand is known.
    /// </summary>
    public static TBuilder RequireActivity<TBuilder>(this TBuilder builder, Activity activity)
        where TBuilder : IEndpointConventionBuilder
    {
        ArgumentNullException.ThrowIfNull(activity);
        return builder.AddEndpointFilter(async (context, next) =>
        {
            var request = context.HttpContext;
            var check = await request.RequestServices.GetRequiredService<IActivityGate>()
                .CheckAsync(activity, brandId: null, request.RequestAborted);
            return check.IsSuccess ? await next(context) : check.ToHttpResult(() => TypedResults.Ok());
        }).ProducesProblems(StatusCodes.Status403Forbidden);
    }
}
