namespace fyp_Humrah.Services.RideManagement.DriverRide
{
    public class RideOperationException : Exception
    {
        // HTTP response ka status code
        public int StatusCode { get; }

        public RideOperationException(
            int statusCode,
            string message
        ) : base(message)
        {
            StatusCode = statusCode;
        }
    }
}