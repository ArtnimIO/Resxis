using System.Collections.Generic;
using System.Linq;
using AwesomeAssertions;
using Xunit;

namespace Resxis.Tests.Generator;

public class DiagnosticTests
{
  private static IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> NeutralMeta(string path) =>
    new Dictionary<string, IReadOnlyDictionary<string, string>>
    {
      [path] = new Dictionary<string, string>
      {
        ["ClassName"] = "Resources",
        ["Namespace"] = "Demo.Loc",
        ["Visibility"] = "public",
      },
    };

  private const string OneKey = "<root><data name=\"A\"><value>1</value></data></root>";

  [Fact]
  public void Generator_ShouldEmitMarker_WhenSingleNeutralFile()
  {
    var result = GeneratorTestHelper.Run(
      files: new Dictionary<string, string> { ["Resources.resx"] = OneKey },
      perFileMetadata: NeutralMeta("Resources.resx"));

    result.Diagnostics.Should().BeEmpty();
    result.GeneratedSources.Should().Contain(s => s.Contains("partial class Resources"));
  }

  [Fact]
  public void Generator_ShouldReportRESXIS001_WhenDuplicateKeyInSameCultureGroup()
  {
    var dup = "<root><data name=\"A\"><value>1</value></data><data name=\"A\"><value>2</value></data></root>";
    var result = GeneratorTestHelper.Run(
      files: new Dictionary<string, string> { ["Resources.resx"] = dup },
      perFileMetadata: NeutralMeta("Resources.resx"));

    result.Diagnostics.Should().Contain(d => d.Id == "RESXIS001");
  }

  [Fact]
  public void Generator_ShouldReportRESXIS002_WhenCultureFileHasNoNeutralSibling()
  {
    var meta = new Dictionary<string, IReadOnlyDictionary<string, string>>
    {
      ["Resources.de.resx"] = new Dictionary<string, string>
      { ["ClassName"] = "Resources", ["Namespace"] = "Demo.Loc", ["Visibility"] = "public" },
    };
    var result = GeneratorTestHelper.Run(
      files: new Dictionary<string, string> { ["Resources.de.resx"] = OneKey },
      perFileMetadata: meta);

    result.Diagnostics.Should().Contain(d => d.Id == "RESXIS002");
  }

  [Fact]
  public void Generator_ShouldReportRESXIS003_WhenNonStringEntryPresent()
  {
    var withRef = "<root><data name=\"LOGO\" type=\"X\"><value>logo.png</value></data></root>";
    var result = GeneratorTestHelper.Run(
      files: new Dictionary<string, string> { ["Resources.resx"] = withRef },
      perFileMetadata: NeutralMeta("Resources.resx"));

    result.Diagnostics.Should().Contain(d => d.Id == "RESXIS003" && d.Severity == Microsoft.CodeAnalysis.DiagnosticSeverity.Warning);
  }

  [Fact]
  public void Generator_ShouldEmitValueProperties_WhenMetadataEnabled()
  {
    var meta = new Dictionary<string, IReadOnlyDictionary<string, string>>
    {
      ["Resources.resx"] = new Dictionary<string, string>
      { ["ClassName"] = "Resources", ["Namespace"] = "Demo.Loc", ["Visibility"] = "public", ["GenerateValueProperties"] = "true" },
    };
    var result = GeneratorTestHelper.Run(
      files: new Dictionary<string, string> { ["Resources.resx"] = "<root><data name=\"A\"><value>1</value></data></root>" },
      perFileMetadata: meta);

    result.Diagnostics.Where(d => d.Severity == Microsoft.CodeAnalysis.DiagnosticSeverity.Error).Should().BeEmpty();
    result.GeneratedSources.Single(s => s.Contains("partial class Resources"))
      .Should().Contain("public static string A => GetResxisValue(\"A\");");
  }

  [Fact]
  public void Generator_ShouldMergeMultipleFiles_IntoOneClass()
  {
    var files = new Dictionary<string, string>
    {
      ["Orders.resx"] = "<root><data name=\"O\"><value>order</value></data></root>",
      ["Products.resx"] = "<root><data name=\"P\"><value>product</value></data></root>",
    };
    var meta = new Dictionary<string, IReadOnlyDictionary<string, string>>
    {
      ["Orders.resx"] = new Dictionary<string, string> { ["ClassName"] = "Resources", ["Namespace"] = "Demo.Loc", ["Visibility"] = "public" },
      ["Products.resx"] = new Dictionary<string, string> { ["ClassName"] = "Resources", ["Namespace"] = "Demo.Loc", ["Visibility"] = "public" },
    };
    var result = GeneratorTestHelper.Run(files, meta);

    result.Diagnostics.Where(d => d.Severity == Microsoft.CodeAnalysis.DiagnosticSeverity.Error).Should().BeEmpty();
    var marker = result.GeneratedSources.Single(s => s.Contains("partial class Resources"));
    marker.Should().Contain("\"O\"").And.Contain("\"P\"");
  }
}
