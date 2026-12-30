namespace AppEngine.Licensing.Tests;

/// <summary>
/// Test di piani, licenze, validità e posti.
/// </summary>
public sealed class LicenseTests : LicensingTestBase
{
    [Fact]
    public async Task An_organization_license_needs_a_seat()
    {
        await PlanAsync();
        await OrganizationAsync(2, "anna");

        Assert.Equal(["export"], await FeaturesAsync(User("anna")));
        Assert.Empty(await FeaturesAsync(User("bruno")));
        Assert.Empty(await FeaturesAsync(User("anna", "other")));
        Assert.Empty(await FeaturesAsync(User("anna", tenant: null)));
        Assert.Empty(await FeaturesAsync(User("ANNA")));
        Assert.Empty(await FeaturesAsync(new ClaimsPrincipal(new ClaimsIdentity([new Claim("sub", "anna")]))));
    }

    // Due tenant diversi nello stesso utente: non si sa quale valga, quindi nessuno
    [Fact]
    public async Task Conflicting_tenant_claims_give_nothing()
    {
        await PlanAsync();
        await OrganizationAsync(1, "anna");
        var user = User("anna");
        ((ClaimsIdentity)user.Identity!).AddClaim(new Claim("tenant_id", "other"));

        Assert.Empty(await FeaturesAsync(user));
    }

    [Fact]
    public async Task A_user_license_works_without_organization_and_within_its_validity()
    {
        await PlanAsync();
        Assert.True((await AdminAsync(admin => admin.CreateUserLicenseAsync("pro", "carla", Now, Now.AddDays(10)))).Success);
        var carla = User("carla", tenant: null);

        Assert.Equal(["export"], await FeaturesAsync(carla));

        Clock.Current = Now.AddTicks(-1);
        Assert.Empty(await FeaturesAsync(carla));

        Clock.Current = Now.AddDays(10);
        Assert.Empty(await FeaturesAsync(carla));
    }

    [Fact]
    public async Task Seats_are_limited_and_can_be_freed()
    {
        await PlanAsync();
        var id = await OrganizationAsync(1, "anna");

        Assert.Equal(FailureReason.Conflict, (await AdminAsync(admin => admin.AssignSeatAsync(id, "bruno"))).FailureReason);
        Assert.True((await AdminAsync(admin => admin.AssignSeatAsync(id, "anna"))).Success);
        Assert.True((await AdminAsync(admin => admin.RemoveSeatAsync(id, "anna"))).Success);
        Assert.True((await AdminAsync(admin => admin.AssignSeatAsync(id, "bruno"))).Success);
        Assert.Empty(await FeaturesAsync(User("anna")));
        Assert.Equal(1, Assert.Single((await AdminAsync(admin => admin.GetLicensesAsync(tenantId: Acme))).Content!).SeatsUsed);
    }

    [Fact]
    public async Task Seats_asked_together_do_not_exceed_the_number()
    {
        await PlanAsync();
        var id = await OrganizationAsync(3);

        var results = await Task.WhenAll(Enumerable.Range(0, 10)
            .Select(i => Task.Run(() => AdminAsync(admin => admin.AssignSeatAsync(id, $"user-{i}")))));

        Assert.Equal(3, results.Count(result => result.Success));
    }

    [Fact]
    public async Task A_plan_is_replaced_and_not_deleted_while_in_use()
    {
        await PlanAsync();
        var id = await OrganizationAsync(1, "anna");

        Assert.True((await AdminAsync(admin => admin.SavePlanAsync("pro", ["import", "export"]))).Success);
        Assert.Equal(["export", "import"], (await FeaturesAsync(User("anna"))).Order());
        Assert.Equal(QuotaStatus.NotIncluded, (await ConsumeAsync(User("anna"))).Status);
        Assert.Equal(FailureReason.Conflict, (await AdminAsync(admin => admin.DeletePlanAsync("pro"))).FailureReason);

        Assert.True((await AdminAsync(admin => admin.DeleteLicenseAsync(id))).Success);
        Assert.True((await AdminAsync(admin => admin.DeletePlanAsync("pro"))).Success);
    }

    [Theory]
    [InlineData("")]
    [InlineData("a b")]
    [InlineData("x'; DROP TABLE Licenses; --")]
    [InlineData("../..")]
    public async Task Hostile_codes_are_rejected(string code)
    {
        Assert.Equal(FailureReason.Validation, (await AdminAsync(admin => admin.SavePlanAsync(code, []))).FailureReason);
        Assert.Equal(FailureReason.Validation, (await AdminAsync(admin => admin.SavePlanAsync("ok", [code]))).FailureReason);
    }

    [Fact]
    public async Task Invalid_licenses_are_rejected()
    {
        await PlanAsync();

        Assert.False((await AdminAsync(admin => admin.CreateOrganizationLicenseAsync("pro", Acme, 0, Now))).Success);
        Assert.False((await AdminAsync(admin => admin.CreateOrganizationLicenseAsync("pro", "a\nb", 1, Now))).Success);
        Assert.False((await AdminAsync(admin => admin.CreateUserLicenseAsync("pro", new string('a', 129), Now))).Success);
        Assert.False((await AdminAsync(admin => admin.CreateUserLicenseAsync("pro", "anna", Now, Now))).Success);
        Assert.Equal(FailureReason.NotFound, (await AdminAsync(admin => admin.CreateUserLicenseAsync("missing", "anna", Now))).FailureReason);
        var unfiltered = await AdminAsync(admin => admin.GetLicensesAsync());
        Assert.Equal(FailureReason.Validation, unfiltered.FailureReason);
        Assert.Equal(new ValidationError("tenantId", LicensingErrorKeys.Tenant), Assert.Single(unfiltered.ValidationErrors));

        var id = await OrganizationAsync(2, "anna", "bruno");
        var reduced = await AdminAsync(admin => admin.UpdateLicenseAsync(id, Now, null, seats: 1));
        Assert.Equal(FailureReason.Validation, reduced.FailureReason);
        Assert.Equal(new ValidationError("seats", LicensingErrorKeys.Seats), Assert.Single(reduced.ValidationErrors));
    }
}
