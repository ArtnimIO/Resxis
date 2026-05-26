using System;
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

  private static bool IsCulture(string candidate)
  {
    if (string.IsNullOrEmpty(candidate))
      return false;

    try
    {
      // On macOS/.NET, GetCultureInfo never throws for arbitrary strings — it returns
      // a "custom unspecified" culture with LCID 4096.  Real BCP-47 cultures have a
      // specific LCID assigned by the platform, so LCID != 4096 is the reliable gate.
      CultureInfo ci = CultureInfo.GetCultureInfo(candidate);
      return ci.LCID != 4096 && !ci.Equals(CultureInfo.InvariantCulture);
    }
    catch (CultureNotFoundException)
    {
      return false;
    }
  }
}
