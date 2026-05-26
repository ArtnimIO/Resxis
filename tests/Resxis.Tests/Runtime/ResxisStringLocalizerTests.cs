using System.Collections.Frozen;
using System.Globalization;
using AwesomeAssertions;
using Microsoft.Extensions.Localization;
using Resxis;
using Xunit;

namespace Resxis.Tests.Runtime;

// Hand-written stand-in for a generated marker type.
public sealed class FakeResources : IResxisResource
{
  public static ResxisResourceSet ResxisResourceSet { get; } = BuildSet();

  private static ResxisResourceSet BuildSet()
  {
    var neutral = new Dictionary<string, string> { ["HELLO"] = "Hello", ["GREET"] = "Hi {0}", ["ONLY_NEUTRAL"] = "N" }
      .ToFrozenDictionary(StringComparer.Ordinal);
    var de = new Dictionary<string, string> { ["HELLO"] = "Hallo", ["GREET"] = "Hallo {0}" }
      .ToFrozenDictionary(StringComparer.Ordinal);
    var tables = new Dictionary<string, FrozenDictionary<string, string>>(StringComparer.OrdinalIgnoreCase)
    { [""] = neutral, ["de"] = de }.ToFrozenDictionary(StringComparer.OrdinalIgnoreCase);
    return new ResxisResourceSet(tables);
  }
}

public class ResxisStringLocalizerTests
{
  private static IStringLocalizer<FakeResources> Localizer() => new ResxisStringLocalizer<FakeResources>();

  private static void WithCulture(string name, Action body)
  {
    var prevUI = CultureInfo.CurrentUICulture;
    var prevFmt = CultureInfo.CurrentCulture;
    try
    {
      CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(name);
      CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(name);
      body();
    }
    finally
    {
      CultureInfo.CurrentUICulture = prevUI;
      CultureInfo.CurrentCulture = prevFmt;
    }
  }

  [Fact]
  public void Indexer_ShouldReturnLocalizedValue_WhenKeyExists() =>
    WithCulture("de", () =>
    {
      var s = Localizer()["HELLO"];
      s.Value.Should().Be("Hallo");
      s.ResourceNotFound.Should().BeFalse();
    });

  [Fact]
  public void Indexer_ShouldReturnKeyAndFlag_WhenKeyMissing() =>
    WithCulture("de", () =>
    {
      var s = Localizer()["MISSING"];
      s.Value.Should().Be("MISSING");
      s.ResourceNotFound.Should().BeTrue();
    });

  [Fact]
  public void IndexerWithArgs_ShouldFormat_WhenKeyExists() =>
    WithCulture("de", () =>
    {
      var s = Localizer()["GREET", "Welt"];
      s.Value.Should().Be("Hallo Welt");
      s.ResourceNotFound.Should().BeFalse();
    });

  [Fact]
  public void GetAllStrings_ShouldReturnMergedKeys_WhenIncludeParentCulturesTrue() =>
    WithCulture("de", () =>
    {
      var all = Localizer().GetAllStrings(includeParentCultures: true).ToList();
      all.Select(x => x.Name).Should().Contain(new[] { "HELLO", "GREET" });
    });

  [Fact]
  public void GetAllStrings_ShouldExcludeNeutralOnlyKeys_WhenIncludeParentCulturesFalse() =>
    WithCulture("de", () =>
    {
      var names = Localizer().GetAllStrings(includeParentCultures: false).Select(x => x.Name).ToList();
      names.Should().Contain(new[] { "HELLO", "GREET" });
      names.Should().NotContain("ONLY_NEUTRAL");
    });
}
