using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Resxis.SourceGenerator.Diagnostics;
using Resxis.SourceGenerator.Emit;
using Resxis.SourceGenerator.Model;
using Resxis.SourceGenerator.Parsing;

namespace Resxis.SourceGenerator;

/// <summary>Incremental source generator that consolidates .resx files into baked <c>IStringLocalizer&lt;T&gt;</c> markers.</summary>
[Generator]
public sealed class ResxisGenerator : IIncrementalGenerator
{
  /// <inheritdoc/>
  public void Initialize(IncrementalGeneratorInitializationContext context)
  {
    // First projection: read content + metadata into an equatable value, discarding the
    // (non-equatable) options provider so the expensive parse below is cached on content/metadata.
    var inputs = context.AdditionalTextsProvider
      .Where(static f => f.Path.EndsWith(".resx", System.StringComparison.OrdinalIgnoreCase))
      .Combine(context.AnalyzerConfigOptionsProvider)
      .Select(static (pair, ct) =>
      {
        var opts = pair.Right.GetOptions(pair.Left);
        string? Meta(string name) =>
          opts.TryGetValue($"build_metadata.AdditionalFiles.{name}", out var v) && v.Length > 0 ? v : null;
        var content = pair.Left.GetText(ct)?.ToString() ?? "";
        var genProps = string.Equals(Meta("GenerateValueProperties"), "true", System.StringComparison.OrdinalIgnoreCase);
        return new FileInput(pair.Left.Path, content, Meta("ClassName"), Meta("Namespace"), Meta("Visibility"), genProps);
      });

    // Second projection: the expensive parse, now cached because FileInput is value-equatable.
    var files = inputs.Select(static (input, ct) => ParseFile(input, ct));

    var rootNamespace = context.AnalyzerConfigOptionsProvider.Select(static (opts, _) =>
      opts.GlobalOptions.TryGetValue("build_property.RootNamespace", out var rn) ? rn : "");

    var collected = files.Collect().Combine(rootNamespace);

    context.RegisterSourceOutput(collected, static (spc, data) => Generate(spc, data.Left, data.Right));
  }

  private static ResxFile ParseFile(FileInput input, System.Threading.CancellationToken ct)
  {
    var parsed = ResxParser.Parse(input.Content);
    var (basePath, culture) = CultureSuffix.Parse(input.Path);

    return new ResxFile(
      Path: input.Path,
      BasePath: basePath,
      Culture: culture,
      ClassName: input.ClassName,
      Namespace: input.Namespace,
      Visibility: input.Visibility,
      Entries: parsed.Entries,
      NonStringKeys: parsed.NonStringKeys,
      GenerateValueProperties: input.GenerateValueProperties);
  }

  private static void Generate(SourceProductionContext spc, ImmutableArray<ResxFile> files, string rootNamespace)
  {
    // Neutral files that declare ClassName define the groups, keyed by base path.
    var neutralByBase = files
      .Where(f => f.Culture.Length == 0 && f.ClassName is not null && f.Namespace is not null)
      .ToDictionary(f => f.BasePath, f => f);

    // Resxis-managed = a neutral declaring file, or a culture file whose neutral sibling declares.
    var managed = new List<ResxFile>();
    foreach (var f in files)
    {
      if (f.Culture.Length == 0)
      {
        if (f.ClassName is not null && f.Namespace is not null) managed.Add(f);
        continue;
      }

      if (neutralByBase.TryGetValue(f.BasePath, out var neutral))
        managed.Add(f with { ClassName = neutral.ClassName, Namespace = neutral.Namespace, Visibility = f.Visibility ?? neutral.Visibility });
      else if (f.ClassName is not null)
        spc.ReportDiagnostic(Diagnostic.Create(ResxisDiagnostics.OrphanCultureFile, Location.None, f.Path, f.Culture)); // RESXIS002
    }

    foreach (var f in managed)
      foreach (var key in f.NonStringKeys)
        spc.ReportDiagnostic(Diagnostic.Create(ResxisDiagnostics.NonStringEntry, Location.None, key, f.Path)); // RESXIS003

    // Group by (Namespace, ClassName).
    var markers = ImmutableArray.CreateBuilder<(string, string)>();
    foreach (var grp in managed.GroupBy(f => (f.Namespace!, f.ClassName!)))
    {
      var (ns, className) = grp.Key;
      var visibility = grp.Select(f => f.Visibility).FirstOrDefault(v => v is not null) ?? "public";

      var cultures = ImmutableArray.CreateBuilder<ResxCulture>();
      foreach (var cultureGrp in grp.GroupBy(f => f.Culture))
      {
        var seen = new HashSet<string>(System.StringComparer.Ordinal);
        var entries = ImmutableArray.CreateBuilder<ResxEntry>();
        foreach (var file in cultureGrp)
          foreach (var e in file.Entries)
          {
            if (!seen.Add(e.Key))
            {
              spc.ReportDiagnostic(Diagnostic.Create(           // RESXIS001
                ResxisDiagnostics.DuplicateKey, Location.None, e.Key, cultureGrp.Key, $"{ns}.{className}", file.Path));
              continue;
            }
            entries.Add(e);
          }
        cultures.Add(new ResxCulture(cultureGrp.Key, entries.ToImmutable()));
      }

      var genProps = grp.FirstOrDefault(f => f.Culture.Length == 0)?.GenerateValueProperties ?? false;
      var group = new ResxGroup(ns, className, visibility, cultures.ToImmutable(), genProps);
      spc.AddSource($"{ns}.{className}.g.cs", SourceEmitter.Emit(group));
      markers.Add((ns, className));
    }

    if (markers.Count > 0)
      spc.AddSource("ResxisLocalizationRegistration.g.cs",
        SourceEmitter.EmitRegistration(rootNamespace, markers.ToImmutable()));
  }
}
