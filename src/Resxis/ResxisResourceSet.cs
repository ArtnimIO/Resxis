using System.Collections.Frozen;
using System.Collections.Generic;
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
  public bool TryGetString(string name, CultureInfo culture, out string? value)
  {
    foreach (var c in FallbackChain(culture))
    {
      if (_tablesByCulture.TryGetValue(c, out var table) && table.TryGetValue(name, out value))
        return true;
    }

    value = null;
    return false;
  }

  /// <summary>Enumerates keys for <paramref name="culture"/>, optionally merging parent cultures (child wins).</summary>
  public IEnumerable<KeyValuePair<string, string>> Enumerate(CultureInfo culture, bool includeParentCultures)
  {
    var seen = new HashSet<string>(StringComparer.Ordinal);

    foreach (var c in FallbackChain(culture))
    {
      if (_tablesByCulture.TryGetValue(c, out var table))
      {
        foreach (var kv in table)
          if (seen.Add(kv.Key))
            yield return kv;
      }

      if (!includeParentCultures)
        yield break;
    }
  }

  private static IEnumerable<string> FallbackChain(CultureInfo culture)
  {
    var c = culture;
    while (true)
    {
      yield return c.Name; // CultureInfo.InvariantCulture.Name == "" -> the neutral table
      if (c.Equals(CultureInfo.InvariantCulture))
        yield break;
      c = c.Parent;
    }
  }
}
