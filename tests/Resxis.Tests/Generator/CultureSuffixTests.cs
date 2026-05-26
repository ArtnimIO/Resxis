using AwesomeAssertions;
using Resxis.SourceGenerator.Parsing;
using Xunit;

namespace Resxis.Tests.Generator;

public class CultureSuffixTests
{
  [Theory]
  [InlineData("Resources.resx", "Resources", "")]
  [InlineData("Resources.de.resx", "Resources", "de")]
  [InlineData("Resources.de-DE.resx", "Resources", "de-DE")]
  [InlineData("/a/b/Orders.fr.resx", "/a/b/Orders", "fr")]
  [InlineData("My.App.Strings.resx", "My.App.Strings", "")] // "Strings" is not a culture
  public void Parse_ShouldSplitBaseAndCulture(string path, string expectedBase, string expectedCulture)
  {
    var (baseName, culture) = CultureSuffix.Parse(path);
    baseName.Should().Be(expectedBase);
    culture.Should().Be(expectedCulture);
  }

  [Fact]
  public void Parse_ShouldTreatCldrOnlyCultureAsCulture_NotNeutral()
  {
    // az-Cyrl is a real CLDR culture whose legacy LCID is 4096; it must NOT be mistaken for part of the base name.
    var (baseName, culture) = CultureSuffix.Parse("Resources.az-Cyrl.resx");
    baseName.Should().Be("Resources");
    culture.Should().Be("az-Cyrl");
  }
}
