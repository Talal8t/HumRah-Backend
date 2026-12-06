using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
namespace fyp_Humrah.Data;
public class MessageModelCacheKeyFactory : IModelCacheKeyFactory
{
    // Flag cache key mein ho warna legacy process nayi column query kar sakta hai.
    public object Create(DbContext context, bool designTime) => context is customDbContext db
        ? (context.GetType(), db.MessageIdempotencyEnabled, db.VehicleManagementEnabled, db.JourneySharingEnabled, db.IndividualRiderFlexibilityEnabled, designTime)
        : (object)(context.GetType(), designTime);
}
