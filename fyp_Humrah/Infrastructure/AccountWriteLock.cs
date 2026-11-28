using fyp_Humrah.Data;
using Microsoft.EntityFrameworkCore;

namespace fyp_Humrah.Infrastructure;

internal static class AccountWriteLock
{
    internal static Task<bool> AcquireAsync(customDbContext db, int userId)
    {
        // Transaction ke andar account row lock lena. Journey start bhi isi lock ko use karta hai.
        return db.Users
            .FromSqlInterpolated($@"SELECT * FROM dbo.[User] WITH (UPDLOCK, HOLDLOCK)
                WHERE UserId = {userId}")
            .AsNoTracking()
            .AnyAsync();
    }
}
