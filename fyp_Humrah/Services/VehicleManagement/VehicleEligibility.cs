using fyp_Humrah.Data;
using fyp_Humrah.Models;
using Microsoft.EntityFrameworkCore;
namespace fyp_Humrah.Services.VehicleManagement;
public static class VehicleEligibility
{
    // Legacy mapping disabled ho toh nayi schema columns query nahi hoti.
    public static IQueryable<Vehicle> Query(customDbContext db) => db.VehicleManagementEnabled
        ? db.Vehicles.Where(v=>v.IsActive && v.DeletedAt==null) : db.Vehicles;
    public static string NormalizeRegistration(string value) => value.Trim(' ').Replace("-","").Replace(" ","").ToUpperInvariant();
    public static bool ValidTypeAndCapacity(string? type,int? seats) =>
        type=="Motorcycle" ? seats==1 : type=="Car" && seats>=1 && seats<=20;
}
