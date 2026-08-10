using Fallout.Common;
using Fallout.Common.IO;
using Fallout.Solutions;
using Fallout.Common.Tools.DotNet;
using Serilog;

class Build : FalloutBuild
{
  public static int Main() => Execute<Build>(x => x.Pack);

  [Parameter("Configuration to build - Default is 'Debug' (local) or 'Release' (server)")]
  readonly Configuration Configuration = IsLocalBuild ? Configuration.Debug : Configuration.Release;

  [Parameter("Package version (e.g. 1.0.0). Defaults to '0.0.0-local' for local builds")]
  readonly string Version = "0.0.0-local";

  [Parameter("NuGet API key for publishing packages")]
  [Secret]
  readonly string? NuGetApiKey;

  [Solution]
  readonly Solution Solution = null!;

  AbsolutePath OutputDirectory => RootDirectory / "output";

  AbsolutePath ResxisProject =>
      RootDirectory / "src" / "Resxis" / "Resxis.csproj";

  Target Clean => _ => _
      .Before(Restore)
      .Executes(() =>
      {
        OutputDirectory.CreateOrCleanDirectory();
      });

  Target Restore => _ => _
      .Executes(() =>
      {
        DotNetTasks.DotNetRestore(s => s
              .SetProjectFile(Solution));
      });

  Target Compile => _ => _
      .DependsOn(Restore)
      .Executes(() =>
      {
        DotNetTasks.DotNetBuild(s => s
              .SetProjectFile(Solution)
              .SetConfiguration(Configuration)
              .SetVersion(Version)
              .SetNoRestore(true));
      });

  Target Test => _ => _
      .DependsOn(Compile)
      .Executes(() =>
      {
        DotNetTasks.DotNetTest(s => s
              .SetProjectFile(Solution)
              .SetConfiguration(Configuration)
              .SetNoBuild(true));
      });

  Target Pack => _ => _
      .DependsOn(Test)
      .Executes(() =>
      {
        // Resxis bundles its source generator DLL directly inside the nupkg
        // (via MSBuild items in Resxis.csproj). A single pack is sufficient.
        DotNetTasks.DotNetPack(s => s
              .SetProject(ResxisProject)
              .SetConfiguration(Configuration)
              .SetNoBuild(true)
              .SetVersion(Version)
              .SetOutputDirectory(OutputDirectory));
      });

  Target SampleCompile => _ => _
      .DependsOn(Pack)
      .Executes(() =>
      {
        var samplesSolution = RootDirectory / "samples" / "Samples.slnx";

        DotNetTasks.DotNetRestore(s => s
              .SetProjectFile(samplesSolution)
              .AddSources(OutputDirectory));

        DotNetTasks.DotNetBuild(s => s
              .SetProjectFile(samplesSolution)
              .SetConfiguration(Configuration)
              .SetNoRestore(true));
      });

  Target Publish => _ => _
      .DependsOn(Pack)
      .Requires(() => NuGetApiKey)
      .Executes(() =>
      {
        var packages = OutputDirectory.GlobFiles("*.nupkg");
        Log.Information("Publishing {Count} package(s)", packages.Count);

        foreach (var package in packages)
        {
          DotNetTasks.DotNetNuGetPush(s => s
                .SetTargetPath(package)
                .SetSource("https://api.nuget.org/v3/index.json")
                .SetApiKey(NuGetApiKey)
                .SetSkipDuplicate(true));
        }
      });
}
