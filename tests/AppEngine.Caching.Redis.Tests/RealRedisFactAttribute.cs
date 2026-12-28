namespace AppEngine.Caching.Redis.Tests;

// A test that needs a real Redis server, set with TestRedis__Host, TestRedis__Password and, if needed,
// TestRedis__Port and TestRedis__UseTls. Without a server it is reported as skipped, with the reason:
// failing would block the build and the publishing where Redis is not available (CLAUDE.md).
internal sealed class RealRedisFactAttribute : FactAttribute
{
    public const string Prefix = "TestRedis__";

    public RealRedisFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(Prefix + "Host")))
        {
            Skip = $"No Redis server: set {Prefix}Host and {Prefix}Password to run this test."; // kit-allow: test-skip — the server is optional, decided by the user on 2026-12-27
        }
    }
}
