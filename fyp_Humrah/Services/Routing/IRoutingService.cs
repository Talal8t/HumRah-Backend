using fyp_Humrah.DTOs.Routing;

namespace fyp_Humrah.Services.Routing;

public enum RoutePreviewError { InvalidInput, NoRoute, Unavailable, Timeout }

public sealed record RoutePreviewResult(RoutePreviewDto? Preview, RoutePreviewError? Error);

public interface IRoutingService
{
    Task<RoutePreviewResult> PreviewAsync(RoutePreviewRequest request, CancellationToken cancellationToken);
}
