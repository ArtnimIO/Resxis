namespace Resxis;

/// <summary>
/// Implemented by generated marker classes (e.g. <c>Resources</c>). Exposes the baked
/// per-culture string tables via a static abstract member so a generic localizer can
/// reach them through the type parameter alone.
/// </summary>
public interface IResxisResource
{
  /// <summary>The baked resource set for this marker type.</summary>
  static abstract ResxisResourceSet ResxisResourceSet { get; }
}
