using System.Globalization;
using AwesomeAssertions;
using CrossAsm.Loc;                                   // generated Resources + AddResxisLocalization
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Xunit;

namespace Resxis.Tests.CrossAssembly;

public class CrossAssemblyTests
{
  private static IStringLocalizer<Resources> Localizer()
  {
    var services = new ServiceCollection();
    services.AddResxisLocalization();              // generated extension
    return services.BuildServiceProvider().GetRequiredService<IStringLocalizer<Resources>>();
  }

  [Fact]
  public void ConsolidatesMultipleFiles_AndLocalizes()
  {
    var prev = CultureInfo.CurrentUICulture;
    try
    {
      CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("de");
      var loc = Localizer();
      loc["HELLO"].Value.Should().Be("Hallo");          // from Strings.de.resx
      loc["GREET", "Welt"].Value.Should().Be("Hallo Welt"); // from Extra.de.resx (consolidated!)
    }
    finally { CultureInfo.CurrentUICulture = prev; }
  }

  [Fact]
  public void KeyConstants_AreGenerated()
    => Resources.ResourceKeys.HELLO.Should().Be("HELLO");
}
