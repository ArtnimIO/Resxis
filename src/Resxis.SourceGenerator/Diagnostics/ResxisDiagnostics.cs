using Microsoft.CodeAnalysis;

namespace Resxis.SourceGenerator.Diagnostics;

internal static class ResxisDiagnostics
{
  public static readonly DiagnosticDescriptor DuplicateKey = new(
    id: "RESXIS001",
    title: "Duplicate resource key",
    messageFormat: "Key '{0}' is defined more than once for culture '{1}' in group '{2}' (file '{3}')",
    category: "Resxis",
    DiagnosticSeverity.Error,
    isEnabledByDefault: true);

  public static readonly DiagnosticDescriptor OrphanCultureFile = new(
    id: "RESXIS002",
    title: "Culture file without neutral sibling",
    messageFormat: "Resource file '{0}' (culture '{1}') has no neutral sibling to attach to",
    category: "Resxis",
    DiagnosticSeverity.Error,
    isEnabledByDefault: true);

  public static readonly DiagnosticDescriptor NonStringEntry = new(
    id: "RESXIS003",
    title: "Non-string resource entry skipped",
    messageFormat: "Entry '{0}' in '{1}' is not a string resource and was skipped",
    category: "Resxis",
    DiagnosticSeverity.Warning,
    isEnabledByDefault: true);
}
