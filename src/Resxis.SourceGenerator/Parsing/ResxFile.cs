using System.Collections.Immutable;
using System.Linq;

namespace Resxis.SourceGenerator.Parsing;

/// <summary>
/// One parsed .resx file plus its resolved metadata. Value-equatable so the incremental
/// pipeline only re-runs downstream work when content or metadata actually changes.
/// </summary>
internal sealed record ResxFile(
  string Path,
  string BasePath,
  string Culture,
  string? ClassName,
  string? Namespace,
  string? Visibility,
  ImmutableArray<ResxEntry> Entries,
  ImmutableArray<string> NonStringKeys,
  bool GenerateValueProperties)
{
  public bool Equals(ResxFile? other)
  {
    if (other is null) return false;
    return Path == other.Path && BasePath == other.BasePath && Culture == other.Culture
      && ClassName == other.ClassName && Namespace == other.Namespace && Visibility == other.Visibility
      && Entries.SequenceEqual(other.Entries) && NonStringKeys.SequenceEqual(other.NonStringKeys)
      && GenerateValueProperties == other.GenerateValueProperties;
  }

  public override int GetHashCode()
  {
    unchecked
    {
      int hash = Path.GetHashCode();
      hash = hash * 397 ^ BasePath.GetHashCode();
      hash = hash * 397 ^ Culture.GetHashCode();
      hash = hash * 397 ^ (ClassName?.GetHashCode() ?? 0);
      hash = hash * 397 ^ (Namespace?.GetHashCode() ?? 0);
      hash = hash * 397 ^ (Visibility?.GetHashCode() ?? 0);
      foreach (var e in Entries) { hash = hash * 397 ^ e.Key.GetHashCode(); hash = hash * 397 ^ e.Value.GetHashCode(); }
      foreach (var k in NonStringKeys) hash = hash * 397 ^ k.GetHashCode();
      hash = hash * 397 ^ GenerateValueProperties.GetHashCode();
      return hash;
    }
  }
}
