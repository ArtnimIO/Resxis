using System.Collections.Frozen;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;

namespace Resxis;

/// <summary>
/// Holds compile-time-baked, per-culture string tables and resolves keys following the
/// standard parent-culture fallback chain (specific culture → parent → … → neutral).
/// </summary>
public sealed class ResxisResourceSet
{
  private readonly FrozenDictionary<string, FrozenDictionary<string, string>> _tablesByCulture;

  /// <param name="tablesByCulture">
  /// Tables keyed by culture name (case-insensitive). The neutral table is keyed by <see cref="string.Empty"/>.
  /// </param>
  public ResxisResourceSet(FrozenDictionary<string, FrozenDictionary<string, string>> tablesByCulture)
    => _tablesByCulture = tablesByCulture;

  /// <summary>Resolves <paramref name="name"/> for <paramref name="culture"/> with parent fallback.</summary>
  public bool TryGetString(string name, CultureInfo culture, [NotNullWhen(true)] out string? value)
  {
    var c = culture;
    while (true)
    {
      if (_tablesByCulture.TryGetValue(c.Name, out var table) && table.TryGetValue(name, out value))
        return true;
      if (c.Equals(CultureInfo.InvariantCulture))
        break;
      c = c.Parent;
    }

    value = null;
    return false;
  }

  /// <summary>
  /// Enumerates keys for <paramref name="culture"/>. When <paramref name="includeParentCultures"/> is
  /// true, parent cultures are merged with the child winning on conflicts; when false, only the exact
  /// culture's own table is returned (empty if that culture has no registered table).
  /// </summary>
  public IEnumerable<KeyValuePair<string, string>> Enumerate(CultureInfo culture, bool includeParentCultures)
  {
    var seen = new HashSet<string>(StringComparer.Ordinal);

    var c = culture;
    while (true)
    {
      if (_tablesByCulture.TryGetValue(c.Name, out var table))
      {
        foreach (var kv in table)
          if (seen.Add(kv.Key))
            yield return kv;
      }

      if (!includeParentCultures || c.Equals(CultureInfo.InvariantCulture))
        yield break;

      c = c.Parent;
    }
  }
}
