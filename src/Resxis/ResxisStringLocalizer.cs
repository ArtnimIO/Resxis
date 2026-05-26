using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Microsoft.Extensions.Localization;

namespace Resxis;

/// <summary>
/// An <see cref="IStringLocalizer{T}"/> backed by compile-time-baked tables on the marker
/// type <typeparamref name="T"/>. No <c>ResourceManager</c>, no satellite assemblies.
/// </summary>
public sealed class ResxisStringLocalizer<T> : IStringLocalizer<T>
  where T : IResxisResource
{
  private static readonly ResxisResourceSet Set = T.ResxisResourceSet;

  /// <inheritdoc />
  public LocalizedString this[string name]
  {
    get
    {
      if (Set.TryGetString(name, CultureInfo.CurrentUICulture, out var value))
        return new LocalizedString(name, value, resourceNotFound: false);
      return new LocalizedString(name, name, resourceNotFound: true);
    }
  }

  /// <inheritdoc />
  public LocalizedString this[string name, params object[] arguments]
  {
    get
    {
      if (Set.TryGetString(name, CultureInfo.CurrentUICulture, out var format))
        return new LocalizedString(name, string.Format(CultureInfo.CurrentCulture, format, arguments), resourceNotFound: false);
      return new LocalizedString(name, name, resourceNotFound: true);
    }
  }

  /// <inheritdoc />
  public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures) =>
    Set.Enumerate(CultureInfo.CurrentUICulture, includeParentCultures)
       .Select(kv => new LocalizedString(kv.Key, kv.Value, resourceNotFound: false));
}
