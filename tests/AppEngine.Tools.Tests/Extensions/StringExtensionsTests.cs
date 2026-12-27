using System.Globalization;
using AppEngine.Tools.Extensions;

namespace AppEngine.Tools.Tests.Extensions;

/// <summary>
/// Test delle estensioni su <see cref="string"/> di AppEngine.Tools.
/// </summary>
public sealed class StringExtensionsTests
{
    [Fact]
    public void ReplaceIgnoreCase_ReplacementIsLiteral_DollarSignsAreNotSubstitutions()
    {
        // Il testo sostitutivo è letterale: "$&" non deve essere interpretato come il testo trovato (issue #193).
        Assert.Equal("a$&$&c", "abc".ReplaceIgnoreCase("b", "$&$&"));
    }

    [Fact]
    public void FirstCharToUpper_IgnoresTheCurrentCulture()
    {
        var previous = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("tr-TR");

            Assert.Equal("Id", "id".FirstCharToUpper());
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }
}
