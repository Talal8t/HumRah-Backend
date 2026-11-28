namespace HumRah.Routing
{
    public interface IRoutingService
    {
        // OSRM se available routes hasil karna
        Task<RouteResponseDto> GetRoutesAsync(
            RouteRequestDto request,
            CancellationToken cancellationToken = default
        );
    }
}