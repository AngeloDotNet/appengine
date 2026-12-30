namespace AppEngine.Licensing.Tests;

/// <summary>
/// Test del consumo delle quote.
/// </summary>
public class QuotaTests : LicensingTestBase
{
    [Fact]
    public async Task The_limit_of_the_organization_and_the_cap_of_the_user_apply_together()
    {
        await PlanAsync(limit: 10, userLimit: 6);
        var id = await OrganizationAsync(2, "anna", "bruno");

        Assert.Equal(QuotaStatus.Granted, (await ConsumeAsync(User("anna"), 6)).Status);
        Assert.Equal(QuotaStatus.Exceeded, (await ConsumeAsync(User("anna"))).Status);
        Assert.Equal(QuotaStatus.Exceeded, (await ConsumeAsync(User("bruno"), 5)).Status);
        Assert.Equal(QuotaStatus.Granted, (await ConsumeAsync(User("bruno"), 4)).Status);

        var usage = (await AdminAsync(admin => admin.GetUsageAsync(id))).Content!;
        Assert.Equal([(null, 10L), ("anna", 6L), ("bruno", 4L)], usage.Select(row => (row.UserId, row.Used)));
    }

    // Il rifiuto per il tetto dell'utente non deve consumare il totale
    [Fact]
    public async Task A_refused_consumption_changes_nothing()
    {
        await PlanAsync(limit: 10, userLimit: 2);
        var id = await OrganizationAsync(1, "anna");

        Assert.Equal(QuotaStatus.Exceeded, (await ConsumeAsync(User("anna"), 3)).Status);

        Assert.All((await AdminAsync(admin => admin.GetUsageAsync(id))).Content!, row => Assert.Equal(0, row.Used));
    }

    [Theory]
    [InlineData(QuotaPeriod.Day, 1, QuotaStatus.Granted)]
    [InlineData(QuotaPeriod.Month, 1, QuotaStatus.Exceeded)]
    [InlineData(QuotaPeriod.Month, 31, QuotaStatus.Granted)]
    [InlineData(QuotaPeriod.None, 400, QuotaStatus.Exceeded)]
    public async Task The_consumption_starts_again_with_the_period(QuotaPeriod period, int daysLater, QuotaStatus expected)
    {
        await PlanAsync(limit: 1, period: period);
        await OrganizationAsync(1, "anna");
        Assert.Equal(QuotaStatus.Granted, (await ConsumeAsync(User("anna"))).Status);

        Clock.Current = Now.AddDays(daysLater);

        Assert.Equal(expected, (await ConsumeAsync(User("anna"))).Status);
    }

    [Fact]
    public async Task A_refund_gives_the_units_back()
    {
        await PlanAsync(limit: 1, userLimit: 1);
        await OrganizationAsync(1, "anna");
        var first = await ConsumeAsync(User("anna"));

        await using (var scope = Provider.CreateAsyncScope())
        {
            await scope.ServiceProvider.GetRequiredService<IQuotaService>().RefundAsync(first.Receipt!);
        }

        Assert.Equal(QuotaStatus.Granted, (await ConsumeAsync(User("anna"))).Status);
    }

    [Fact]
    public async Task Without_a_seat_or_a_license_the_quota_is_not_included()
    {
        await PlanAsync();
        await OrganizationAsync(1, "anna");

        Assert.Equal(QuotaStatus.NotIncluded, (await ConsumeAsync(User("bruno"))).Status);
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => ConsumeAsync(User("anna"), 0));
    }

    [Fact]
    public async Task Consumptions_asked_together_do_not_exceed_the_limits()
    {
        await PlanAsync(limit: 10, userLimit: 7);
        await OrganizationAsync(2, "anna", "bruno");

        var results = await Task.WhenAll(Enumerable.Range(0, 30)
            .Select(i => Task.Run(() => ConsumeAsync(User(i % 2 == 0 ? "anna" : "bruno")))));

        Assert.Equal(10, results.Count(result => result.Status == QuotaStatus.Granted));
    }
}
