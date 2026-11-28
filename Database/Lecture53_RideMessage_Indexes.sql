-- Chat history ke liye booking aur message ID par index.
IF NOT EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE object_id = OBJECT_ID(N'dbo.RideMessage')
      AND name = N'IX_RideMessage_Booking_Message'
)
BEGIN
    CREATE INDEX IX_RideMessage_Booking_Message
        ON dbo.RideMessage (BookingId, MessageId)
        INCLUDE (RideShareId, SenderUserId, RecipientUserId, ReadAt);
END;

-- Unread inbox count ke liye recipient aur booking index.
IF NOT EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE object_id = OBJECT_ID(N'dbo.RideMessage')
      AND name = N'IX_RideMessage_Recipient_Booking_Unread'
)
BEGIN
    CREATE INDEX IX_RideMessage_Recipient_Booking_Unread
        ON dbo.RideMessage (RecipientUserId, BookingId, MessageId)
        INCLUDE (RideShareId, SenderUserId, ReadAt)
        WHERE ReadAt IS NULL;
END;
