// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;

namespace HyperPresentation.Icons.Tests;

/// <summary>A small project that references the Linux end point's package, built outside the repository so only the package's own build files are in play.</summary>
[DebuggerDisplay("ConsumerProject: {Folder}")]
internal sealed class ConsumerProject : IDisposable
{
    /// <summary>The name of the project and its assembly.</summary>
    internal const string Name = "Consumer";

    /// <summary>The start of the name of every baked icon's resource.</summary>
    private const string ResourcePrefix = "HyperPresentation.Icons.";

    /// <summary>The ending of the name of the manifest of a layout's bake.</summary>
    private const string ManifestEnding = ".hpicons";

    /// <summary>Initializes a new instance of the <see cref="ConsumerProject"/> class that only references the package.</summary>
    /// <param name="feed">The packed packages.</param>
    internal ConsumerProject(PackedFeed feed)
        : this(feed, string.Empty, string.Empty)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="ConsumerProject"/> class.</summary>
    /// <param name="feed">The packed packages.</param>
    /// <param name="properties">What the project file adds as properties, or empty for nothing.</param>
    /// <param name="items">What the project file adds as items, or empty for nothing.</param>
    internal ConsumerProject(PackedFeed feed, string properties, string items)
        : this(feed, properties, items, "HyperPresentation.Platform.Linux")
    {
    }

    /// <summary>Initializes a new instance of the <see cref="ConsumerProject"/> class that references a chosen package.</summary>
    /// <param name="feed">The packed packages.</param>
    /// <param name="properties">What the project file adds as properties, or empty for nothing.</param>
    /// <param name="items">What the project file adds as items, or empty for nothing.</param>
    /// <param name="package">The package the project references.</param>
    internal ConsumerProject(PackedFeed feed, string properties, string items, string package)
    {
        Folder = Directory.CreateTempSubdirectory("hpconsumer-").FullName;
        File.WriteAllText(Path.Combine(Folder, $"{Name}.csproj"), ProjectText(feed.Version, properties, items, package));
        File.WriteAllText(Path.Combine(Folder, "nuget.config"), SourcesText(feed.Folder));
    }

    /// <summary>Gets the project's folder.</summary>
    internal string Folder { get; }

    /// <summary>Gets the text of the project file.</summary>
    internal string ProjectFile => File.ReadAllText(Path.Combine(Folder, $"{Name}.csproj"));

    /// <summary>Gets the folder a build writes the app to, which the build is told rather than left to the environment's configuration.</summary>
    internal string Output => Path.Combine(Folder, "out");

    /// <summary>Gets the path of the assembly a build makes.</summary>
    private string Assembly => Path.Combine(Output, $"{Name}.dll");

    /// <summary>Writes a file into the project.</summary>
    /// <param name="name">The file's name.</param>
    /// <param name="text">The file's text.</param>
    internal void Write(string name, string text) => File.WriteAllText(Path.Combine(Folder, name), text);

    /// <summary>Builds the project with no setting on the command line.</summary>
    /// <returns>How the build ended.</returns>
    internal Task<CommandResult> BuildAsync() => BuildAsync([]);

    /// <summary>Builds the project with more arguments.</summary>
    /// <param name="arguments">The arguments, such as a property.</param>
    /// <returns>The build's result.</returns>
    internal Task<CommandResult> BuildAsync(string[] arguments) =>
        DotNetCommand.RunAsync(Folder, ["build", "-c", "Debug", "-o", Output, "-v", "q", "--nologo", "-nodeReuse:false", .. arguments], CancellationToken.None);

    /// <summary>Lists the files a build left in the app's folder.</summary>
    /// <returns>The files' names, without their folders.</returns>
    internal string[] OutputFiles() =>
        Directory.Exists(Output) ? [.. Directory.GetFiles(Output, "*", SearchOption.AllDirectories).Select(Path.GetFileName).OfType<string>()] : [];

    /// <summary>Finds the manifests of the bake in the project's intermediate files.</summary>
    /// <returns>The manifests' paths.</returns>
    internal string[] Manifests() =>
        Directory.Exists(Path.Combine(Folder, "obj")) ? Directory.GetFiles(Path.Combine(Folder, "obj"), $"*{ManifestEnding}", SearchOption.AllDirectories) : [];

    /// <summary>Lists the baked icons embedded in the assembly the build made, by reading its metadata.</summary>
    /// <returns>The names of the resources that hold baked icons.</returns>
    internal string[] BakedResources()
    {
        using var stream = File.OpenRead(Assembly);
        using var pe = new PEReader(stream);
        var metadata = pe.GetMetadataReader();
        var names = metadata.ManifestResources.Select(handle => metadata.GetString(metadata.GetManifestResource(handle).Name));
        return [.. names.Where(static name => name.StartsWith(ResourcePrefix, StringComparison.Ordinal))];
    }

    /// <summary>Tells whether the assembly the build made references another assembly.</summary>
    /// <param name="name">The other assembly's name.</param>
    /// <returns><see langword="true"/> when it does.</returns>
    internal bool References(string name)
    {
        using var stream = File.OpenRead(Assembly);
        using var pe = new PEReader(stream);
        var metadata = pe.GetMetadataReader();
        return metadata.AssemblyReferences.Any(handle => metadata.GetString(metadata.GetAssemblyReference(handle).Name) == name);
    }

    /// <inheritdoc/>
    void IDisposable.Dispose() => Directory.Delete(Folder, recursive: true);

    /// <summary>Makes the text of a project file that references a package.</summary>
    /// <param name="version">The package's version.</param>
    /// <param name="properties">What is added as properties, or empty for nothing.</param>
    /// <param name="items">What is added as items, or empty for nothing.</param>
    /// <param name="package">The package referenced.</param>
    /// <returns>The text.</returns>
    private static string ProjectText(string version, string properties, string items, string package) =>
        $"""
        <Project Sdk="Microsoft.NET.Sdk">
          <PropertyGroup>
            <TargetFramework>net11.0</TargetFramework>
            <OutputType>Library</OutputType>
            <Nullable>enable</Nullable>
            <ImplicitUsings>enable</ImplicitUsings>{properties}
          </PropertyGroup>
          <ItemGroup>
            <PackageReference Include="{package}" Version="{version}" />{items}
          </ItemGroup>
        </Project>
        """;

    /// <summary>Makes the text of the file that says where packages come from.</summary>
    /// <param name="feed">The folder of the packed packages.</param>
    /// <returns>The text.</returns>
    private static string SourcesText(string feed) =>
        $"""
        <configuration>
          <packageSources>
            <clear />
            <add key="packed" value="{feed}" />
            <add key="nuget" value="https://api.nuget.org/v3/index.json" />
          </packageSources>
        </configuration>
        """;
}
