using System.Collections.Immutable;
using Resxis.SourceGenerator.Parsing;

namespace Resxis.SourceGenerator.Model;

/// <summary>Entries for one culture within a group ("" = neutral).</summary>
internal sealed record ResxCulture(string Culture, ImmutableArray<ResxEntry> Entries);

/// <summary>All cultures that consolidate into one generated class.</summary>
internal sealed record ResxGroup(
  string Namespace,
  string ClassName,
  string Visibility,
  ImmutableArray<ResxCulture> Cultures,
  bool GenerateValueProperties = false);
