using fyp_Humrah.Models;
using fyp_Humrah.Services.RideManagement.DriverRide;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
namespace fyp_Humrah.Services.Common.Messaging;
public static class MessageIdempotencyPolicy
{
    public const string IndexName = "UX_RideMessage_Sender_ClientId";
    public static string Validate(bool enabled, Guid? id, string? input)
    {
        string text = (input ?? "").Trim();
        if (text.Length == 0 || text.Length > 500)
            throw new RideOperationException(400, "Message must contain 1 to 500 characters.");
        if (id == Guid.Empty || (enabled && !id.HasValue))
            throw new RideOperationException(400, "A nonempty clientMessageId UUID is required.");
        // Disabled server UUID ko silently ignore nahi karta.
        if (!enabled && id.HasValue)
            throw new RideOperationException(409, "Message UUID cutover is not enabled.");
        return text;
    }
    public static void ValidateRetry(RideMessage message, int userId, int rideId,
        int bookingId, int recipientId, string text)
    {
        // Generic conflict: doosri conversation ka text ya ID disclose nahi karna.
        if (message.SenderUserId != userId || message.RideShareId != rideId ||
            message.BookingId != bookingId || message.RecipientUserId != recipientId ||
            !string.Equals(message.MessageText, text, StringComparison.Ordinal))
            throw new RideOperationException(409, "Client message identifier was already used.");
    }
    // EF transient SQL failure ko InvalidOperationException mein wrap kar sakta hai.
    public static int? SqlErrorNumber(Exception error)
    {
        for(Exception? current=error;current!=null;current=current.InnerException)
            if(current is SqlException sql) return sql.Number;
        return null;
    }
    public static bool IsIdentifierConflict(DbUpdateException error)
    {
        // Sirf approved key collision ko recover karna, unrelated constraints ko nahi.
        return error.InnerException is SqlException sql && sql.Errors.Cast<SqlError>().Any(e =>
            (e.Number == 2601 || e.Number == 2627) &&
            e.Message.Contains("'" + IndexName + "'", StringComparison.Ordinal));
    }
}
