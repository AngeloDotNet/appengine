namespace AppEngine.Caching.Tests;

public sealed class CacheKeysTests
{
    [Fact]
    public void Keys_HaveTheDocumentedForm()
    {
        Assert.Equal("t:acme:k:orders:1", CacheKeys.ForTenant("acme", "orders:1"));
        Assert.Equal("u:42:k:orders", CacheKeys.ForUser("42", "orders"));
        Assert.Equal("t:acme:u:42:k:orders", CacheKeys.ForTenantUser("acme", "42", "orders"));
    }

    [Fact]
    public void Keys_OfDifferentOwners_NeverCollide()
    {
        string[] keys =
        [
            CacheKeys.ForTenant("a", "x"),
            CacheKeys.ForTenant("b", "x"),
            CacheKeys.ForUser("a", "x"),
            CacheKeys.ForTenantUser("a", "b", "x"),
            CacheKeys.ForTenantUser("b", "a", "x"),
            CacheKeys.ForTenant("a", "u:b:k:x"),
        ];

        Assert.Equal(keys.Length, keys.Distinct().Count());
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("a:u:b")]
    [InlineData("a\r\nb")]
    [InlineData("a\0b")]
    public void Keys_HostileIdentifier_Throws(string? id)
    {
        Assert.ThrowsAny<ArgumentException>(() => CacheKeys.ForTenant(id!, "x"));
        Assert.ThrowsAny<ArgumentException>(() => CacheKeys.ForUser(id!, "x"));
        Assert.ThrowsAny<ArgumentException>(() => CacheKeys.ForTenantUser(id!, "1", "x"));
        Assert.ThrowsAny<ArgumentException>(() => CacheKeys.ForTenantUser("1", id!, "x"));
    }

    [Fact]
    public void Keys_TooLongIdentifier_ThrowsWithoutEchoingIt()
    {
        var id = new string('z', CacheKeys.MaxIdentifierLength + 1);

        var exception = Assert.Throws<ArgumentException>(() => CacheKeys.ForUser(id, "x"));

        Assert.Equal("userId", exception.ParamName);
        Assert.DoesNotContain(id, exception.Message);
        Assert.NotEmpty(CacheKeys.ForUser(id[1..], "x"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData(" ")]
    public void Keys_BlankKey_Throws(string? key)
        => Assert.ThrowsAny<ArgumentException>(() => CacheKeys.ForTenant("a", key!));
}
