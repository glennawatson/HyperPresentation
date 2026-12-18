// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Icons.Tests;

/// <summary>Checks that a project that references the packages builds for Apple silicon only.</summary>
/// <param name="feed">The packed packages the projects restore from.</param>
[ClassDataSource<PackedFeed>(Shared = SharedType.PerTestSession)]
[Category("Packaging")]
public sealed class AppleSiliconOnlyTests(PackedFeed feed)
{
    /// <summary>Verifies a build for an Intel Mac stops with an error that says what to use instead.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task AnIntelMacBuild_IsStopped()
    {
        var run = await PrepareAsync("osx-x64");

        await Assert.That(run.Output).Contains("HPMAC001");
        await Assert.That(run.Output).Contains("osx-arm64");
    }

    /// <summary>Verifies an Apple silicon build is not stopped.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task AnAppleSiliconBuild_IsNotStopped()
    {
        var run = await PrepareAsync("osx-arm64");

        await Assert.That(run.Succeeded).IsTrue().Because(run.Output);
    }

    /// <summary>
    /// Restores an app that references the baking package, as every end point's package does, and runs the first step of a build that
    /// looks at the runtime identifier.
    /// </summary>
    /// <param name="runtimeIdentifier">The runtime identifier built for.</param>
    /// <returns>How MSBuild ran.</returns>
    private async Task<CommandResult> PrepareAsync(string runtimeIdentifier)
    {
        using var project = new ConsumerProject(feed, "\n    <OutputType>Exe</OutputType>", string.Empty, "HyperPresentation.Icons.Baking");
        project.Write("Program.cs", "System.Console.WriteLine();");

        return await DotNetCommand.RunAsync(
            project.Folder,
            ["msbuild", "-restore", "-nologo", "-v:q", "-nodeReuse:false", $"-p:RuntimeIdentifier={runtimeIdentifier}", "-t:PrepareForBuild"],
            CancellationToken.None);
    }
}
