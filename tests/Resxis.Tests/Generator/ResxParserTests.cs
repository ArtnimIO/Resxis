using AwesomeAssertions;
using Resxis.SourceGenerator.Parsing;
using Xunit;

namespace Resxis.Tests.Generator;

public class ResxParserTests
{
  private const string Resx = """
    <root>
      <data name="HELLO" xml:space="preserve"><value>Hello</value></data>
      <data name="BYE"><value>Goodbye</value></data>
      <data name="LOGO" type="System.Resources.ResXFileRef"><value>logo.png;System.Drawing.Bitmap</value></data>
    </root>
    """;

  [Fact]
  public void Parse_ShouldReturnStringEntries()
  {
    var result = ResxParser.Parse(Resx);
    result.Entries.Should().HaveCount(2);
    result.Entries.Should().Contain(e => e.Key == "HELLO" && e.Value == "Hello");
    result.Entries.Should().Contain(e => e.Key == "BYE" && e.Value == "Goodbye");
  }

  [Fact]
  public void Parse_ShouldReportNonStringEntries()
  {
    var result = ResxParser.Parse(Resx);
    result.NonStringKeys.Should().ContainSingle().Which.Should().Be("LOGO");
  }
}
