using System.Collections.Frozen;
using System.Globalization;
using AwesomeAssertions;
using Resxis;
using Xunit;

namespace Resxis.Tests.Runtime;

public class ResxisResourceSetTests
{
  private static ResxisResourceSet Build()
  {
    var neutral = new Dictionary<string, string> { ["HELLO"] = "Hello", ["ONLY_NEUTRAL"] = "N" }
      .ToFrozenDictionary(StringComparer.Ordinal);
    var de = new Dictionary<string, string> { ["HELLO"] = "Hallo" }
      .ToFrozenDictionary(StringComparer.Ordinal);
    var tables = new Dictionary<string, FrozenDictionary<string, string>>(StringComparer.OrdinalIgnoreCase)
    {
      [""] = neutral,
      ["de"] = de,
    }.ToFrozenDictionary(StringComparer.OrdinalIgnoreCase);
    return new ResxisResourceSet(tables);
  }

  [Fact]
  public void TryGetString_ShouldReturnCultureValue_WhenKeyExistsInCulture()
  {
    Build().TryGetString("HELLO", CultureInfo.GetCultureInfo("de"), out var value).Should().BeTrue();
    value.Should().Be("Hallo");
  }

  [Fact]
  public void TryGetString_ShouldFallBackToParent_WhenSpecificCultureMissing()
  {
    // de-DE has no own table -> falls back to "de"
    Build().TryGetString("HELLO", CultureInfo.GetCultureInfo("de-DE"), out var value).Should().BeTrue();
    value.Should().Be("Hallo");
  }

  [Fact]
  public void TryGetString_ShouldFallBackToNeutral_WhenKeyMissingInCulture()
  {
    Build().TryGetString("ONLY_NEUTRAL", CultureInfo.GetCultureInfo("de"), out var value).Should().BeTrue();
    value.Should().Be("N");
  }

  [Fact]
  public void TryGetString_ShouldReturnFalse_WhenKeyUnknown()
  {
    Build().TryGetString("MISSING", CultureInfo.GetCultureInfo("de"), out var value).Should().BeFalse();
    value.Should().BeNull();
  }

  [Fact]
  public void Enumerate_ShouldMergeParentCultures_WhenIncludeParentCulturesTrue()
  {
    var all = Build().Enumerate(CultureInfo.GetCultureInfo("de"), includeParentCultures: true);
    all.Should().Contain(kv => kv.Key == "HELLO" && kv.Value == "Hallo");
    all.Should().Contain(kv => kv.Key == "ONLY_NEUTRAL" && kv.Value == "N");
  }

  [Fact]
  public void Enumerate_ShouldReturnOnlyCulture_WhenIncludeParentCulturesFalse()
  {
    var all = Build().Enumerate(CultureInfo.GetCultureInfo("de"), includeParentCultures: false);
    all.Should().ContainSingle(kv => kv.Key == "HELLO");
    all.Should().NotContain(kv => kv.Key == "ONLY_NEUTRAL");
  }

  [Fact]
  public void Enumerate_ShouldReturnEmpty_WhenIncludeParentCulturesFalseAndCultureHasNoTable()
  {
    var all = Build().Enumerate(CultureInfo.GetCultureInfo("fr"), includeParentCultures: false);
    all.Should().BeEmpty();
  }
}
