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
    // Per-file parsed model (value-equatable -> cached).
    var files = context.AdditionalTextsProvider
      .Where(f => f.Path.EndsWith(".resx", System.StringComparison.OrdinalIgnoreCase))
      .Combine(context.AnalyzerConfigOptionsProvider)
      .Select(static (pair, ct) => ParseFile(pair.Left, pair.Right, ct))
      .Where(static f => f is not null)
      .Select(static (f, _) => f!);

    var rootNamespace = context.AnalyzerConfigOptionsProvider.Select(static (opts, _) =>
      opts.GlobalOptions.TryGetValue("build_property.RootNamespace", out var rn) ? rn : "");

    var collected = files.Collect().Combine(rootNamespace);

    context.RegisterSourceOutput(collected, static (spc, data) => Generate(spc, data.Left, data.Right));
  }

  private static ResxFile? ParseFile(AdditionalText text, Microsoft.CodeAnalysis.Diagnostics.AnalyzerConfigOptionsProvider provider, System.Threading.CancellationToken ct)
  {
    var content = text.GetText(ct)?.ToString() ?? "";
    var parsed = ResxParser.Parse(content);
    var (basePath, culture) = CultureSuffix.Parse(text.Path);

    var opts = provider.GetOptions(text);
    string? Meta(string name) => opts.TryGetValue($"build_metadata.AdditionalFiles.{name}", out var v) && v.Length > 0 ? v : null;

    return new ResxFile(
      Path: text.Path,
      BasePath: basePath,
      Culture: culture,
      ClassName: Meta("ClassName"),
      Namespace: Meta("Namespace"),
      Visibility: Meta("Visibility"),
      Entries: parsed.Entries,
      NonStringKeys: parsed.NonStringKeys);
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
                ResxisDiagnostics.DuplicateKey, Location.None, e.Key, cultureGrp.Key, $"{ns}.{className}"));
              continue;
            }
            entries.Add(e);
          }
        cultures.Add(new ResxCulture(cultureGrp.Key, entries.ToImmutable()));
      }

      var group = new ResxGroup(ns, className, visibility, cultures.ToImmutable());
      spc.AddSource($"{ns}.{className}.g.cs", SourceEmitter.Emit(group));
      markers.Add((ns, className));
    }

    if (markers.Count > 0)
      spc.AddSource("ResxisLocalizationRegistration.g.cs",
        SourceEmitter.EmitRegistration(rootNamespace, markers.ToImmutable()));
  }
}
