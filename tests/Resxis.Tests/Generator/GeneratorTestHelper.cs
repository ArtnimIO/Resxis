using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Text;

namespace Resxis.Tests.Generator;

/// <summary>An <see cref="AdditionalText"/> backed by an in-memory string.</summary>
public sealed class InMemoryAdditionalText(string path, string content) : AdditionalText
{
  public override string Path { get; } = path;
  public override SourceText GetText(CancellationToken cancellationToken = default)
    => SourceText.From(content, System.Text.Encoding.UTF8);
}

/// <summary>Supplies per-file <c>build_metadata.AdditionalFiles.*</c> and global <c>build_property.*</c> options.</summary>
public sealed class TestOptionsProvider(
  IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> perFile,
  IReadOnlyDictionary<string, string> global) : AnalyzerConfigOptionsProvider
{
  public override AnalyzerConfigOptions GlobalOptions { get; } = new Options(global);
  public override AnalyzerConfigOptions GetOptions(SyntaxTree tree) => new Options(new Dictionary<string, string>());
  public override AnalyzerConfigOptions GetOptions(AdditionalText textFile)
    => new Options(perFile.TryGetValue(textFile.Path, out var d) ? d : new Dictionary<string, string>());

  private sealed class Options(IReadOnlyDictionary<string, string> values) : AnalyzerConfigOptions
  {
    public override bool TryGetValue(string key, out string value)
    {
      if (values.TryGetValue(key, out var v)) { value = v; return true; }
      value = string.Empty; return false;
    }
  }
}

public static class GeneratorTestHelper
{
  public sealed record Result(
    ImmutableArray<string> GeneratedSources,
    ImmutableArray<Diagnostic> Diagnostics);

  /// <param name="files">path → raw .resx content.</param>
  /// <param name="perFileMetadata">path → metadata name (e.g. "ClassName") → value.</param>
  /// <param name="globalProperties">build_property name → value (e.g. "RootNamespace").</param>
  public static Result Run(
    IReadOnlyDictionary<string, string> files,
    IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>>? perFileMetadata = null,
    IReadOnlyDictionary<string, string>? globalProperties = null)
  {
    var compilation = CSharpCompilation.Create(
      "TestAsm",
      syntaxTrees: [],
      references: [],
      options: new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

    var additionalTexts = files.Select(f => (AdditionalText)new InMemoryAdditionalText(f.Key, f.Value)).ToImmutableArray();

    // Map raw metadata names ("ClassName") to the build_metadata key the generator reads.
    var perFile = (perFileMetadata ?? new Dictionary<string, IReadOnlyDictionary<string, string>>())
      .ToDictionary(
        kv => kv.Key,
        kv => (IReadOnlyDictionary<string, string>)kv.Value.ToDictionary(
          m => $"build_metadata.AdditionalFiles.{m.Key}", m => m.Value));

    var global = (globalProperties ?? new Dictionary<string, string>())
      .ToDictionary(kv => $"build_property.{kv.Key}", kv => kv.Value);

    var driver = CSharpGeneratorDriver.Create(
      generators: [new global::Resxis.SourceGenerator.ResxisGenerator().AsSourceGenerator()],
      additionalTexts: additionalTexts,
      optionsProvider: new TestOptionsProvider(perFile, global));

    var ran = driver.RunGenerators(compilation);
    var runResult = ran.GetRunResult();

    var sources = runResult.Results
      .SelectMany(r => r.GeneratedSources)
      .Select(s => s.SourceText.ToString())
      .ToImmutableArray();

    return new Result(sources, runResult.Diagnostics);
  }
}
