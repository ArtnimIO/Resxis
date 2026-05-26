namespace Resxis.SourceGenerator.Parsing;

/// <summary>
/// Equatable projection of a .resx AdditionalFile (content + resolved metadata) used as the
/// incremental pipeline's cache key, so XML parsing only re-runs when content or metadata changes.
/// </summary>
internal sealed record FileInput(
  string Path,
  string Content,
  string? ClassName,
  string? Namespace,
  string? Visibility,
  bool GenerateValueProperties);
