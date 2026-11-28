using System.ComponentModel.DataAnnotations;
namespace fyp_Humrah.DTOs.Vehicle;
public class VehicleManagementOptions { public bool Enabled { get; set; } }
public class RegisterVehicleDto : UpdateVehicleDto
{
    [Required,MaxLength(10)] public override string? VehicleType { get; set; }="";
    [Required,MaxLength(30)] public string RegistrationNumber { get; set; }="";
    [MaxLength(100)] public string? RegistrationAuthority { get; set; }
}
public class VehicleStateDto { [Required] public byte[] RowVersion { get; set; }=[]; }
public class VehicleDocumentUploadDto
{
    [Required] public IFormFile File { get; set; }=null!;
    [Required] public string DocumentType { get; set; }="";
    [MaxLength(100)] public string? DocumentNumber { get; set; }
}
