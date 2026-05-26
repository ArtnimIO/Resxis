using System.Collections.Immutable;
using AwesomeAssertions;
using Resxis.SourceGenerator.Emit;
using Resxis.SourceGenerator.Model;
using Resxis.SourceGenerator.Parsing;
using Xunit;

namespace Resxis.Tests.Generator;

public class SourceEmitterTests
{
  private static ResxGroup Group()
  {
    var neutral = new ResxCulture("", ImmutableArray.Create(
      new ResxEntry("HELLO", "Hello"), new ResxEntry("GREET", "Hi \"{0}\"")));
    var de = new ResxCulture("de", ImmutableArray.Create(
      new ResxEntry("HELLO", "Hallo")));
    return new ResxGroup(
      Namespace: "Demo.Loc",
      ClassName: "Resources",
      Visibility: "public",
      Cultures: ImmutableArray.Create(neutral, de));
  }

  [Fact]
  public void Emit_ShouldDeclareNonStaticPartialMarkerImplementingInterface()
  {
    var src = SourceEmitter.Emit(Group());
    src.Should().Contain("namespace Demo.Loc");
    src.Should().Contain("public partial class Resources : global::Resxis.IResxisResource");
    src.Should().NotContain("static partial class Resources");
  }

  [Fact]
  public void Emit_ShouldExposeStaticAbstractResourceSet()
  {
    SourceEmitter.Emit(Group())
      .Should().Contain("static global::Resxis.ResxisResourceSet global::Resxis.IResxisResource.ResxisResourceSet");
  }

  [Fact]
  public void Emit_ShouldEscapeStringValues()
  {
    // The verbatim value contains a quote; the emitted literal must be escaped.
    SourceEmitter.Emit(Group()).Should().Contain("\\\"{0}\\\"");
  }

  [Fact]
  public void Emit_ShouldGenerateKeyConstants()
  {
    var src = SourceEmitter.Emit(Group());
    src.Should().Contain("public const string HELLO = \"HELLO\";");
    src.Should().Contain("public const string GREET = \"GREET\";");
  }

  [Fact]
  public void Emit_ShouldGenerateValueProperties_WhenEnabled()
  {
    var src = SourceEmitter.Emit(Group() with { GenerateValueProperties = true });
    src.Should().Contain("private static string GetResxisValue(");
    src.Should().Contain("public static string HELLO => GetResxisValue(\"HELLO\");");
    src.Should().Contain("public static string GREET => GetResxisValue(\"GREET\");");
  }

  [Fact]
  public void Emit_ShouldNotGenerateValueProperties_WhenDisabled()
  {
    SourceEmitter.Emit(Group()).Should().NotContain("GetResxisValue");
  }

  [Fact]
  public void EmitRegistration_ShouldRegisterClosedLocalizerPerMarker()
  {
    var reg = SourceEmitter.EmitRegistration(
      rootNamespace: "Demo.Loc",
      markers: ImmutableArray.Create(("Demo.Loc", "Resources")));
    reg.Should().Contain("public static partial class ResxisLocalizationRegistration");
    reg.Should().Contain(
      "global::Microsoft.Extensions.DependencyInjection.Extensions.ServiceCollectionDescriptorExtensions.TryAddSingleton");
    reg.Should().Contain("global::Microsoft.Extensions.Localization.IStringLocalizer<global::Demo.Loc.Resources>");
    reg.Should().Contain("global::Resxis.ResxisStringLocalizer<global::Demo.Loc.Resources>");
  }
}
