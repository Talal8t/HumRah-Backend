using System.Data;
using fyp_Humrah.DTOs.Vehicle;
using fyp_Humrah.DTOs.DriverDocuments;
using fyp_Humrah.Infrastructure;
using fyp_Humrah.Models;
using fyp_Humrah.Services.RideManagement.DriverRide;
using Microsoft.EntityFrameworkCore;
namespace fyp_Humrah.Services.VehicleManagement;

public partial class DriverVehicleService
{
    private static readonly string[] VehicleTypes=["VEHICLE_REGISTRATION","VEHICLE_FRONT","VEHICLE_REAR","VEHICLE_SIDE"];
    private void RequireEnabled()
    {
        if(!_db.VehicleManagementEnabled) throw new RideOperationException(503,"Vehicle management awaits approved schema activation.");
    }
    private async Task OwnAccountAsync(int userId)
    {
        await HumrahWriteCoordinator.AcquireAsync(_db);
        if(!await AccountWriteLock.AcquireAsync(_db,userId)) throw new RideOperationException(404,"Account not found.");
    }
    private Task<Vehicle?> OwnedAsync(int userId,int id)=>_db.Vehicles.SingleOrDefaultAsync(v=>v.UserId==userId && v.VehicleId==id);
    private async Task NotInUseAsync(int id)
    {
        if(await _db.RideShares.AnyAsync(r=>r.VehicleId==id && r.RideStatus!="Completed" && r.RideStatus!="Cancelled"))
            throw new RideOperationException(409,"Finish or cancel this vehicle's unfinished rides first.");
    }
    private static VehicleDto MapVehicle(Vehicle v)=>new()
    {
        VehicleId=v.VehicleId,Make=v.Make,Model=v.Model,Color=v.Color,ModelYear=v.ModelYear,
        PassengerCapacity=v.PassengerCapacity,RegistrationNumber=v.RegistrationNumber,RegistrationAuthority=v.RegistrationAuthority,
        IsVerified=v.IsVerified==true,VehicleType=v.VehicleType,IsActive=v.IsActive,DeletedAt=v.DeletedAt,RowVersion=v.RowVersion
    };
    private async Task<List<VehicleDto>> GetManagedVehiclesAsync(int userId,bool includeRemoved=false)
    {
        var query=_db.Vehicles.AsNoTracking().Where(v=>v.UserId==userId);
        if(!includeRemoved)query=query.Where(v=>v.DeletedAt==null);
        return (await query.OrderBy(v=>v.VehicleId).ToListAsync()).Select(MapVehicle).ToList();
    }
    public async Task<VehicleDto> RegisterAsync(int userId,RegisterVehicleDto input)
    {
        RequireEnabled();
        if(!VehicleEligibility.ValidTypeAndCapacity(input.VehicleType,input.PassengerCapacity) ||
            string.IsNullOrWhiteSpace(input.Make) || string.IsNullOrWhiteSpace(input.Model) || string.IsNullOrWhiteSpace(input.Color) ||
            !input.ModelYear.HasValue || input.ModelYear<1980 || input.ModelYear>DateTime.UtcNow.Year+1)
            throw new RideOperationException(400,"Invalid vehicle type, capacity or details.");
        string number=VehicleEligibility.NormalizeRegistration(input.RegistrationNumber);
        if(number.Length==0 || number.Length>30 || input.RegistrationNumber.Trim().Length>30)
            throw new RideOperationException(400,"Invalid registration number.");
        await using var tx=await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        await OwnAccountAsync(userId);
        // SQL computed-column normalization se milti hui comparison; unique index final protection hai.
        var existing=await _db.Vehicles.SingleOrDefaultAsync(v=>v.RegistrationNumber!=null &&
            v.RegistrationNumber.Trim().Replace("-","").Replace(" ","").ToUpper()==number);
        Vehicle vehicle;
        if(existing!=null)
        {
            if(existing.UserId!=userId || existing.DeletedAt==null)
                throw new RideOperationException(409,"Registration number is already registered.");
            if(input.RowVersion==null || !existing.RowVersion.SequenceEqual(input.RowVersion))
                throw new RideOperationException(409,"Refresh the removed vehicle before re-registration.");
            await NotInUseAsync(existing.VehicleId);
            vehicle=existing;vehicle.DeletedAt=null;vehicle.DeactivatedAt=null;vehicle.IsActive=true;
            vehicle.IsVerified=false; // Explicit re-registration ke baad document recheck zaroori hai.
        }
        else {vehicle=new Vehicle{UserId=userId,RegistrationNumber=input.RegistrationNumber.Trim(),IsActive=true,IsVerified=false};_db.Vehicles.Add(vehicle);}
        vehicle.VehicleType=input.VehicleType;vehicle.Make=input.Make.Trim();vehicle.Model=input.Model.Trim();
        vehicle.Color=input.Color.Trim();vehicle.ModelYear=input.ModelYear;vehicle.PassengerCapacity=input.PassengerCapacity;
        vehicle.RegistrationAuthority=input.RegistrationAuthority?.Trim();
        await _db.SaveChangesAsync();await RecalculateDriverAsync(userId);await _db.SaveChangesAsync();await tx.CommitAsync();
        return MapVehicle(vehicle);
    }
    public async Task<VehicleDto> ChangeStateAsync(int userId,int vehicleId,string action,byte[] rowVersion)
    {
        RequireEnabled();await using var tx=await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        await OwnAccountAsync(userId);var vehicle=await OwnedAsync(userId,vehicleId)??throw new RideOperationException(404,"Vehicle not found.");
        bool already=action=="deactivate" && !vehicle.IsActive && vehicle.DeletedAt==null || action=="remove" && vehicle.DeletedAt!=null || action=="reactivate" && vehicle.IsActive && vehicle.DeletedAt==null;
        if(already){await tx.CommitAsync();return MapVehicle(vehicle);}
        if(rowVersion.Length!=8 || !vehicle.RowVersion.SequenceEqual(rowVersion))throw new RideOperationException(409,"Vehicle changed. Refresh first.");
        await NotInUseAsync(vehicleId);var now=DateTime.UtcNow;
        switch(action)
        {
            case "deactivate":vehicle.IsActive=false;vehicle.DeactivatedAt=now;break;
            case "remove":vehicle.IsActive=false;vehicle.DeactivatedAt??=now;vehicle.DeletedAt=now;break;
            case "reactivate":vehicle.IsActive=true;vehicle.DeactivatedAt=null;vehicle.DeletedAt=null;break;
            case "reverify":
                if(!vehicle.IsActive || vehicle.DeletedAt!=null)throw new RideOperationException(409,"Reactivate the vehicle first.");
                if(vehicle.VehicleType!=null)
                {
                    if(!await HasVehicleDocumentsAsync(vehicleId))throw new RideOperationException(409,"Complete vehicle documents before reverification.");
                    vehicle.IsVerified=true;
                }
                break;
            default:throw new RideOperationException(400,"Unsupported vehicle action.");
        }
        // IsVerified history deactivate/remove se erase nahi hoti; active eligibility alag check hoti hai.
        await _db.SaveChangesAsync();await RecalculateDriverAsync(userId);await _db.SaveChangesAsync();await tx.CommitAsync();return MapVehicle(vehicle);
    }
    private async Task<VehicleUpdateResult> EditManagedVehicleAsync(int userId,int vehicleId,UpdateVehicleDto input)
    {
        await using var tx=await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable);await OwnAccountAsync(userId);
        var vehicle=await OwnedAsync(userId,vehicleId);if(vehicle==null || vehicle.DeletedAt!=null)return VehicleUpdateResult.NotFound;
        if(input.RowVersion==null || input.RowVersion.Length!=8 || !vehicle.RowVersion.SequenceEqual(input.RowVersion))
            throw new RideOperationException(409,"Vehicle changed. Refresh first.");
        await NotInUseAsync(vehicleId);
        if(!VehicleEligibility.ValidTypeAndCapacity(input.VehicleType??vehicle.VehicleType??"Car",input.PassengerCapacity) ||
            string.IsNullOrWhiteSpace(input.Make)||string.IsNullOrWhiteSpace(input.Model)||string.IsNullOrWhiteSpace(input.Color)||
            !input.ModelYear.HasValue||input.ModelYear<1980||input.ModelYear>DateTime.UtcNow.Year+1)return VehicleUpdateResult.InvalidDetails;
        bool identityChanged=(input.VehicleType!=null && input.VehicleType!=vehicle.VehicleType)||vehicle.Make!=input.Make.Trim()||vehicle.Model!=input.Model.Trim()||vehicle.ModelYear!=input.ModelYear||vehicle.PassengerCapacity!=input.PassengerCapacity;
        if(input.VehicleType!=null)vehicle.VehicleType=input.VehicleType;
        vehicle.Make=input.Make.Trim();vehicle.Model=input.Model.Trim();vehicle.ModelYear=input.ModelYear;vehicle.Color=input.Color.Trim();vehicle.PassengerCapacity=input.PassengerCapacity;
        if(identityChanged)vehicle.IsVerified=false;
        await _db.SaveChangesAsync();await RecalculateDriverAsync(userId);await _db.SaveChangesAsync();await tx.CommitAsync();return VehicleUpdateResult.Updated;
    }
    private async Task<bool> HasVehicleDocumentsAsync(int id)
    {
        var types=await _db.DriverDocuments.Where(d=>d.VehicleId==id && d.VerificationStatus=="Approved")
            .Select(d=>d.DocumentType).Distinct().ToListAsync();
        return VehicleTypes.All(t=>types.Contains(t));
    }
    private async Task RecalculateDriverAsync(int userId)
    {
        var user=await _db.Users.SingleAsync(u=>u.UserId==userId);
        var documents=await _db.DriverDocuments.Where(d=>d.UserId==userId && d.VerificationStatus=="Approved" && d.VehicleId==null).ToListAsync();
        var today=DateOnly.FromDateTime(DateTime.UtcNow.AddHours(5));
        bool personal=new[]{"CNIC_FRONT","CNIC_BACK","IDENTITY_PHOTO","LICENSE"}.All(t=>documents.Any(d=>d.DocumentType==t && (!d.ExpiryDate.HasValue || d.ExpiryDate>=today)));
        user.DriverVerified=personal && await VehicleEligibility.Query(_db).AnyAsync(v=>v.UserId==userId && v.IsVerified==true);
    }
    public async Task<List<DriverDocumentDto>> GetVehicleDocumentsAsync(int userId,int vehicleId)
    {
        RequireEnabled();if(await OwnedAsync(userId,vehicleId)==null)throw new RideOperationException(404,"Vehicle not found.");
        var documents=await _db.DriverDocuments.AsNoTracking().Where(d=>d.UserId==userId && d.VehicleId==vehicleId).OrderByDescending(d=>d.DocumentId).ToListAsync();
        return documents.Select(d=>new DriverDocumentDto{DocumentId=d.DocumentId,VehicleId=d.VehicleId,DocumentType=d.DocumentType,VerificationStatus=d.VerificationStatus,ExpiryDate=d.ExpiryDate,UploadedAt=d.UploadedAt,FileUrl=$"/api/driver/documents/{d.DocumentId}/file"}).ToList();
    }
    public async Task<int> UploadDocumentAsync(int userId,int vehicleId,VehicleDocumentUploadDto input,CancellationToken ct=default)
    {
        RequireEnabled();if(!VehicleTypes.Contains(input.DocumentType))throw new RideOperationException(400,"Unsupported vehicle document type.");
        if(input.DocumentType=="VEHICLE_REGISTRATION" && string.IsNullOrWhiteSpace(input.DocumentNumber))throw new RideOperationException(400,"Registration document number required.");
        if(!await _db.Vehicles.AsNoTracking().AnyAsync(v=>v.UserId==userId && v.VehicleId==vehicleId))throw new RideOperationException(404,"Vehicle not found.");
        string stored=await _storage!.SaveImageAsync(input.File,ct);bool committed=false;
        try
        {
            await using var tx=await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable,ct);await OwnAccountAsync(userId);
            var vehicle=await OwnedAsync(userId,vehicleId)??throw new RideOperationException(404,"Vehicle not found.");
            if(vehicle.DeletedAt!=null || vehicle.VehicleType==null)throw new RideOperationException(409,"A current vehicle with an explicit type is required.");
            await NotInUseAsync(vehicleId);
            if(input.DocumentType=="VEHICLE_REGISTRATION" && VehicleEligibility.NormalizeRegistration(input.DocumentNumber!)!=VehicleEligibility.NormalizeRegistration(vehicle.RegistrationNumber!))throw new RideOperationException(400,"Document registration number differs from this vehicle.");
            // Existing offline FYP policy: validated private image submission is Approved; no government verification claim.
            var document=new DriverDocument{UserId=userId,VehicleId=vehicleId,DocumentType=input.DocumentType,DocumentNumber=input.DocumentNumber?.Trim(),DocumentPath=stored,UploadedAt=DateTime.UtcNow,VerificationStatus="Approved"};
            _db.DriverDocuments.Add(document);await _db.SaveChangesAsync(ct);
            vehicle.IsVerified=await HasVehicleDocumentsAsync(vehicleId);await _db.SaveChangesAsync(ct);await RecalculateDriverAsync(userId);await _db.SaveChangesAsync(ct);await tx.CommitAsync(ct);committed=true;return document.DocumentId;
        }
        finally{if(!committed)await _storage.DeleteAsync(stored);}
    }
}
