// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

extern alias BuildTask;

using CsCheck;
using TaskUnderTest = BuildTask::HyperPresentation.Icons.BakeAppIconTask;

namespace HyperPresentation.Icons.Tests;

/// <summary>Checks the MSBuild task that writes the app's icon files.</summary>
public sealed class BakeAppIconTaskTests
{
    /// <summary>The app's id in the tests.</summary>
    private const string Id = "org.example.app";

    /// <summary>The most bytes of noise in a fuzzer.</summary>
    private const int MostBytes = 40;

    /// <summary>Verifies what the task hands the build for each end point: an application icon, a resource by name, or a folder to copy.</summary>
    /// <param name="endPoint">The end point.</param>
    /// <param name="application">Whether it gives an application icon.</param>
    /// <param name="resources">The resources it gives.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("Windows", true, 0)]
    [Arguments("MacOS", false, 1)]
    [Arguments("Linux", false, 1)]
    public async Task Execute_HandsTheBuildItsFiles(string endPoint, bool application, int resources)
    {
        using var folder = new IconFolder();
        var task = Task(folder, folder.Write("app.svg", IconSamples.Svg(IconSamples.Red)), endPoint);

        await Assert.That(task.Execute()).IsTrue();
        await Assert.That(task.ApplicationIcon.Length > 0).IsEqualTo(application);
        await Assert.That(task.InstallDirectory.Length > 0).IsEqualTo(!application);
        await Assert.That(task.Resources.Length).IsEqualTo(resources);
        await Assert.That(Array.TrueForAll(task.Resources, static item => item.GetMetadata("LogicalName").Length > 0)).IsTrue();
    }

    /// <summary>Verifies a Linux bake leaves the desktop entry out when the app's description writes it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Execute_WithoutEntry_WritesNone()
    {
        using var folder = new IconFolder();
        var task = Task(folder, folder.Write("app.svg", IconSamples.Svg(IconSamples.Red)), IconSamples.Linux);
        task.WithoutEntry = true;

        await Assert.That(task.Execute()).IsTrue();
        await Assert.That(Directory.GetFiles(task.InstallDirectory, "*.desktop", SearchOption.AllDirectories)).IsEmpty();
    }

    /// <summary>Verifies that a source that is not there fails the build with an error.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Execute_OfAMissingSource_LogsAnError()
    {
        using var folder = new IconFolder();
        var engine = new FakeBuildEngine();
        var task = Task(folder, folder.Combine("none.svg"), IconSamples.Linux);
        task.BuildEngine = engine;

        await Assert.That(task.Execute()).IsFalse();
        await Assert.That(engine.Errors).IsNotEmpty();
    }

    /// <summary>Fuzzes the task: a source of any bytes succeeds or fails with an error, and never throws.</summary>
    [Test]
    [Category("Fuzz")]
    public void Execute_AnySource_NeverThrows()
    {
        using var folder = new IconFolder();
        var source = folder.Combine("noise.png");
        Gen.Byte.Array[0, MostBytes].Sample(
            bytes =>
            {
                File.WriteAllBytes(source, bytes);
                _ = Task(folder, source, IconSamples.Linux).Execute();
            },
            iter: FuzzCounts.Iterations,
            threads: 1);
    }

    /// <summary>Makes a task over a source.</summary>
    /// <param name="folder">The test's folder.</param>
    /// <param name="source">The source's path.</param>
    /// <param name="endPoint">The end point.</param>
    /// <returns>The task.</returns>
    private static TaskUnderTest Task(IconFolder folder, string source, string endPoint) => new()
    {
        BuildEngine = new FakeBuildEngine(),
        Source = source,
        EndPoint = endPoint,
        OutputDirectory = folder.Combine("out"),
        ApplicationId = Id,
        ApplicationName = "Example",
        Program = "example",
    };
}
