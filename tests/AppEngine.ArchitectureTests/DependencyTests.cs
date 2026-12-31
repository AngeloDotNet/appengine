namespace AppEngine.ArchitectureTests;

/// <summary>
/// Dipendenze ammesse tra i pacchetti: si legge dai file di progetto, quindi una dipendenza nuova va dichiarata qui.
/// </summary>
public sealed class DependencyTests
{
    private const string Metapackage = "AppEngine";

    private static readonly Dictionary<string, string[]> Allowed = new()
    {
        ["AppEngine"] = ["Auth", "EFCore", "Errors", "Localization", "OpenApi", "Results", "Security", "Serialization", "Tools", "Validations"],
        ["AppEngine.Auth"] = [],
        ["AppEngine.Auth.Identity"] = ["Auth"],
        ["AppEngine.Auth.Keycloak"] = [],
        ["AppEngine.Caching"] = [],
        ["AppEngine.Caching.Redis"] = ["Caching"],
        ["AppEngine.CorrelationId"] = [],
        ["AppEngine.EFCore"] = ["Results.Abstractions", "Validations"],
        ["AppEngine.EFCore.Repositories"] = ["EFCore", "Results.Abstractions"],
        ["AppEngine.EFCore.UnitOfWork"] = [],
        ["AppEngine.HealthChecks"] = [],
        ["AppEngine.Errors"] = [],
        ["AppEngine.Idempotency"] = [],
        ["AppEngine.Idempotency.Redis"] = ["Idempotency"],
        ["AppEngine.Licensing"] = ["Results.Abstractions"],
        ["AppEngine.Localization"] = [],
        ["AppEngine.Logging.Serilog"] = [],
        ["AppEngine.OpenApi"] = [],
        ["AppEngine.Permissions"] = ["Caching", "Results"],
        ["AppEngine.Results"] = ["Results.Abstractions"],
        ["AppEngine.Results.Abstractions"] = [],
        ["AppEngine.Security"] = [],
        ["AppEngine.Serialization"] = [],
        ["AppEngine.Tools"] = ["Auth", "OpenApi"],
        ["AppEngine.Validations"] = []
    };

    // Pacchetti facoltativi: chi installa il metapacchetto non li deve ricevere
    private static readonly string[] Optional =
    [
        "AppEngine.Auth.Identity", "AppEngine.Auth.Keycloak", "AppEngine.Caching", "AppEngine.Caching.Redis", "AppEngine.CorrelationId", "AppEngine.EFCore.Repositories",
        "AppEngine.EFCore.UnitOfWork",
        "AppEngine.HealthChecks", "AppEngine.Idempotency", "AppEngine.Idempotency.Redis", "AppEngine.Licensing", "AppEngine.Logging.Serilog", "AppEngine.Permissions"
    ];

    private static readonly Dictionary<string, XDocument> Projects = Directory
        .EnumerateFiles(Path.Combine(RepositoryRoot(), "src"), "*.csproj", SearchOption.AllDirectories)
        .ToDictionary(path => Path.GetFileNameWithoutExtension(path), XDocument.Load);

    public static TheoryData<string> ProjectNames => [.. Projects.Keys.Order()];

    [Fact]
    public void Every_project_has_its_rule()
        => Assert.Equal(Allowed.Keys.Order(), Projects.Keys.Order());

    [Theory]
    [MemberData(nameof(ProjectNames))]
    public void Project_references_are_the_allowed_ones(string project)
    {
        var expected = Allowed[project].Select(name => $"AppEngine.{name}").Order();

        Assert.Equal(expected, References(project, "ProjectReference").Order());
    }

    [Fact]
    public void The_metapackage_does_not_bring_optional_packages()
        => Assert.Empty(Closure(Metapackage).Intersect(Optional));

    [Theory]
    [InlineData("Serilog", "AppEngine.Logging.Serilog")]
    [InlineData("ZiggyCreatures", "AppEngine.Caching")]
    [InlineData("StackExchange", "AppEngine.Caching.Redis", "AppEngine.Idempotency.Redis")]
    [InlineData("Microsoft.EntityFrameworkCore", "AppEngine.EFCore", "AppEngine.Licensing", "AppEngine.Permissions")]
    [InlineData("Scalar", "AppEngine.OpenApi")]
    [InlineData("Swashbuckle", "AppEngine.OpenApi")]
    public void A_third_party_library_stays_in_its_packages(string library, params string[] owners)
    {
        var intruders = Projects.Keys
            .Where(project => !owners.Any(owner => project == owner || project.StartsWith($"{owner}.", StringComparison.Ordinal)))
            .Where(project => References(project, "PackageReference").Any(id => id.Contains(library, StringComparison.Ordinal)));

        Assert.Empty(intruders);
    }

    // Vale anche per le dipendenze transitive, che compaiono solo nei lock file
    [Fact]
    public void OperationResults_is_not_used_anymore()
    {
        var root = RepositoryRoot();
        var files = new[] { "src", "tests" }
            .SelectMany(folder => Directory.EnumerateDirectories(Path.Combine(root, folder)))
            .SelectMany(Directory.EnumerateFiles)
            .Where(path => path.EndsWith(".csproj", StringComparison.Ordinal) || Path.GetFileName(path) == "packages.lock.json")
            .Append(Path.Combine(root, "Directory.Packages.props"));

        Assert.DoesNotContain(files, path => File.ReadAllText(path).Contains("OperationResult", StringComparison.OrdinalIgnoreCase));
    }

    private static IEnumerable<string> References(string project, string kind)
        => Projects[project].Descendants(kind)
            .Select(reference => reference.Attribute("Include")!.Value)
            // Nei file di progetto il separatore è la barra rovesciata anche su Linux
            .Select(include => kind == "ProjectReference" ? Path.GetFileNameWithoutExtension(include.Replace('\\', '/')) : include);

    private static IEnumerable<string> Closure(string project)
        => References(project, "ProjectReference").SelectMany(reference => Closure(reference).Prepend(reference)).Distinct();

    private static string RepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "AppEngine.slnx")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new DirectoryNotFoundException("AppEngine.slnx not found above the test folder.");
    }
}
