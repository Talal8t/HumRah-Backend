using fyp_Humrah.DTOs.Vehicle;

using fyp_Humrah.DTOs.DriverVerification;

namespace fyp_Humrah.Services.Verification.DriverVerification;

public interface IDriverVerificationService
{
    Task<int> AddVehicleAsync(int userId, AddVehicleDto request, CancellationToken cancellationToken);
    Task<bool> CanSubmitAsync(int userId);
    Task<int> SubmitDriverVerificationAsync(
        int userId,
        DriverVerificationRequestDto request,
        CancellationToken cancellationToken = default);

    Task<DriverVerificationStatusDto?> GetStatusAsync(
        int userId,
        CancellationToken cancellationToken = default);

}

