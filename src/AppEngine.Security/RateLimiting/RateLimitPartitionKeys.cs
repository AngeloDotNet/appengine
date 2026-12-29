namespace AppEngine.Security.RateLimiting;

internal static class RateLimitPartitionKeys
{
    public static string? ForUser(HttpContext context)
    {
        var user = context.User;
        if (user.Identity?.IsAuthenticated != true)
        {
            return null;
        }

        var id = user.FindFirstValue(ClaimTypes.NameIdentifier) ?? user.FindFirstValue("sub") ?? user.Identity.Name;

        return string.IsNullOrEmpty(id) ? null : $"user:{id}";
    }

    public static string ForAddress(HttpContext context)
    {
        var address = context.Connection.RemoteIpAddress;
        if (address is null)
        {
            return "address:unknown";
        }

        if (address.IsIPv4MappedToIPv6)
        {
            address = address.MapToIPv4();
        }

        // Un client IPv6 dispone di solito di un intero /64: contare il singolo indirizzo si aggirerebbe cambiandolo
        return address.AddressFamily == AddressFamily.InterNetworkV6
            ? $"address:{new IPAddress([.. address.GetAddressBytes()[..8], .. new byte[8]])}/64"
            : $"address:{address}";
    }
}
