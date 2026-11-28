
using fyp_Humrah.DTOs.Vehicle;

namespace fyp_Humrah.Services.VehicleManagement;

public interface IDriverVehicleService
{
    Task<VehicleDto> RegisterAsync(int userId,RegisterVehicleDto input);
    Task<VehicleDto> ChangeStateAsync(int userId,int vehicleId,string action,byte[] rowVersion);
    Task<int> UploadDocumentAsync(int userId,int vehicleId,VehicleDocumentUploadDto input, CancellationToken ct=default);
    Task<List<fyp_Humrah.DTOs.DriverDocuments.DriverDocumentDto>> GetVehicleDocumentsAsync(int userId,int vehicleId);
    // Driver ki all vehicles retrieve karna
    Task<List<VehicleDto>> GetMyVehiclesAsync(int userId);

    // Driver ki specific vehicle retrieve karna
    Task<VehicleDto?> GetVehicleByIdAsync(int userId,int vehicleId);

    // Existing vehicle ki details update karna
    Task<VehicleUpdateResult> UpdateVehicleAsync(int userId,int vehicleId,UpdateVehicleDto request);
}
