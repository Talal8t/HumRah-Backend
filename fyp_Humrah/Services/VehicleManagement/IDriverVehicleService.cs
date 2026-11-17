
using fyp_Humrah.DTOs.Vehicle;

namespace fyp_Humrah.Services.VehicleManagement;

public interface IDriverVehicleService
{
    // Driver ki all vehicles retrieve karna
    Task<List<VehicleDto>> GetMyVehiclesAsync(int userId);

    // Driver ki specific vehicle retrieve karna
    Task<VehicleDto?> GetVehicleByIdAsync(int userId,int vehicleId);

    // Existing vehicle ki details update karna
    Task<VehicleUpdateResult> UpdateVehicleAsync(int userId,int vehicleId,UpdateVehicleDto request);
}
