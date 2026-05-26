# Resxis

A source-generated, satellite-assembly-free `IStringLocalizer` that consolidates multiple `.resx` files into one `Resources` class.

See `docs/` for design.

## Value Properties (opt-in)

Set `GenerateValueProperties="true"` on the neutral `.resx` `AdditionalFiles` entry to generate a `public static string {KEY}` property per resource key:

```xml
<ItemGroup>
  <AdditionalFiles Include="Resources.resx"
    ClassName="Resources" Namespace="My.App" Visibility="public"
    GenerateValueProperties="true" />
</ItemGroup>
```

Each generated property returns the culture-aware value for `CultureInfo.CurrentUICulture`, falling back to the key name if no translation is found. This enables `[Display(ResourceType = typeof(Resources), Name = nameof(Resources.MY_KEY))]` to work correctly at runtime via reflection.
