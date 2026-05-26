using System.Text;

namespace Resxis.SourceGenerator.Emit;

/// <summary>Turns an arbitrary resource key into a valid C# identifier for a const member name.</summary>
internal static class IdentifierSanitizer
{
  public static string Sanitize(string key)
  {
    if (string.IsNullOrEmpty(key)) return "_";

    var sb = new StringBuilder(key.Length);
    foreach (var ch in key)
      sb.Append(char.IsLetterOrDigit(ch) || ch == '_' ? ch : '_');

    if (!(char.IsLetter(sb[0]) || sb[0] == '_'))
      sb.Insert(0, '_');

    return sb.ToString();
  }
}
