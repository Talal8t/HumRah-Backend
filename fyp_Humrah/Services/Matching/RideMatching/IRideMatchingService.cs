using fyp_Humrah.DTOs.Rides;

namespace fyp_Humrah.Services.Matching.RideMatching;

public interface IRideMatchingService
{
    Task<IReadOnlyList<RideMatchDto>?> SearchAsync(int riderId, RideDiscoveryRequest request,
        CancellationToken cancellationToken);
}
