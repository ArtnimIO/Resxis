using System.Globalization;
using System.IO;

namespace Resxis.SourceGenerator.Parsing;

/// <summary>Splits a .resx path into its neutral base path and culture (empty = neutral).</summary>
internal static class CultureSuffix
{
  /// <returns>(basePathWithoutCulture, cultureName). <c>basePath</c> keeps the directory; both drop ".resx".</returns>
  public static (string BasePath, string Culture) Parse(string path)
  {
    string dir = Path.GetDirectoryName(path) ?? string.Empty;
    string fileNoExt = Path.GetFileNameWithoutExtension(path); // e.g. "Resources.de"

    int lastDot = fileNoExt.LastIndexOf('.');
    if (lastDot > 0)
    {
      string candidate = fileNoExt.Substring(lastDot + 1);
      if (IsCulture(candidate))
      {
        string baseFile = fileNoExt.Substring(0, lastDot);
        return (Combine(dir, baseFile), candidate);
      }
    }

    return (Combine(dir, fileNoExt), string.Empty);
  }

  private static string Combine(string dir, string file)
    => string.IsNullOrEmpty(dir) ? file : dir + "/" + file;

  private static readonly System.Lazy<System.Collections.Generic.HashSet<string>> KnownCultures =
    new System.Lazy<System.Collections.Generic.HashSet<string>>(BuildKnownCultures);

  private static System.Collections.Generic.HashSet<string> BuildKnownCultures()
  {
    var set = new System.Collections.Generic.HashSet<string>(System.StringComparer.OrdinalIgnoreCase);
    try
    {
      foreach (var c in CultureInfo.GetCultures(CultureTypes.AllCultures))
        if (!string.IsNullOrEmpty(c.Name))
          set.Add(c.Name);
    }
    catch
    {
      // Globalization-invariant mode: GetCultures may throw. Fall back to an empty set
      // (every candidate treated as non-culture / neutral).
    }
    return set;
  }

  private static bool IsCulture(string candidate)
    => !string.IsNullOrEmpty(candidate) && KnownCultures.Value.Contains(candidate);
}
