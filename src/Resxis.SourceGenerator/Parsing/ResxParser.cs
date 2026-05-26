using System.Collections.Generic;
using System.Collections.Immutable;
using System.Xml.Linq;

namespace Resxis.SourceGenerator.Parsing;

/// <summary>A single string resource entry.</summary>
internal readonly record struct ResxEntry(string Key, string Value);

/// <summary>Parse output: string entries plus the keys of skipped non-string entries.</summary>
internal sealed record ResxParseResult(
  ImmutableArray<ResxEntry> Entries,
  ImmutableArray<string> NonStringKeys);

/// <summary>Parses the &lt;data&gt; nodes of a .resx document. Strings only; typed entries are reported, not emitted.</summary>
internal static class ResxParser
{
  public static ResxParseResult Parse(string content)
  {
    var entries = ImmutableArray.CreateBuilder<ResxEntry>();
    var nonString = ImmutableArray.CreateBuilder<string>();

    XDocument doc;
    try { doc = XDocument.Parse(content); }
    catch { return new ResxParseResult(ImmutableArray<ResxEntry>.Empty, ImmutableArray<string>.Empty); }

    var root = doc.Root;
    if (root is null) return new ResxParseResult(ImmutableArray<ResxEntry>.Empty, ImmutableArray<string>.Empty);

    foreach (var data in root.Elements("data"))
    {
      var name = data.Attribute("name")?.Value;
      if (string.IsNullOrEmpty(name)) continue;

      // Typed/binary entries carry a "type" or "mimetype" attribute. Strings have neither.
      if (data.Attribute("type") is not null || data.Attribute("mimetype") is not null)
      {
        nonString.Add(name!);
        continue;
      }

      var value = data.Element("value")?.Value ?? string.Empty;
      entries.Add(new ResxEntry(name!, value));
    }

    return new ResxParseResult(entries.ToImmutable(), nonString.ToImmutable());
  }
}
