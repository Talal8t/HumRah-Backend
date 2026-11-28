namespace HumRah.Routing
{
    public class RoutingException : Exception
    {
        // Error ki category identify karna
        public string Code { get; }

        public RoutingException(
            string code,
            string message
        ) : base(message)
        {
            Code = code;
        }
    }
}