using AwesomeAssertions;
using Resxis.SourceGenerator.Emit;
using Xunit;

namespace Resxis.Tests.Generator;

public class IdentifierSanitizerTests
{
  [Theory]
  [InlineData("FEEDBACK_TITLE", "FEEDBACK_TITLE")]
  [InlineData("Save.Button", "Save_Button")]
  [InlineData("123abc", "_123abc")]
  [InlineData("with space", "with_space")]
  [InlineData("class", "@class")]
  [InlineData("value", "value")] // contextual keyword — stays as-is
  public void Sanitize_ShouldProduceValidIdentifier(string key, string expected)
    => IdentifierSanitizer.Sanitize(key).Should().Be(expected);
}
