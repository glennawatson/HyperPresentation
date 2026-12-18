// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

extern alias BuildTask;

using CsCheck;
using TaskUnderTest = BuildTask::HyperPresentation.Icons.WriteAppDescriptionTask;

namespace HyperPresentation.Icons.Tests;

/// <summary>Checks the MSBuild task that reads an app's description.</summary>
public sealed class WriteAppDescriptionTaskTests
{
    /// <summary>The name of the description's file.</summary>
    private const string FileName = "app.ui.json";

    /// <summary>The most bytes of noise in a fuzzer.</summary>
    private const int MostBytes = 40;

    /// <summary>The app's and the program's name.</summary>
    private const string Example = "Example";

    /// <summary>The Linux end point's name.</summary>
    private const string Linux = "Linux";

    /// <summary>The errors of two runs that each fail.</summary>
    private const int BothRuns = 2;

    /// <summary>Verifies the build is told the app's names and version.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Execute_TellsTheBuildTheApp()
    {
        using var folder = new IconFolder();
        var task = Task(folder, folder.Write(FileName, DescribedApps.Everything), string.Empty);

        await Assert.That(task.Execute()).IsTrue();
        await Assert.That(task.Id).IsEqualTo("org.example.app");
        await Assert.That(task.Name).IsEqualTo(Example);
        await Assert.That(task.Version).IsEqualTo("1.2.3.4");
        await Assert.That(task.DescribedVersion).IsEqualTo("1.2.3.4");
        await Assert.That(task.Publisher).IsEqualTo("Example & Sons");
        await Assert.That(task.Summary).IsEqualTo("Keeps <example> files");
        await Assert.That(task.Copyright).IsEqualTo("(c) Example");
        await Assert.That(task.Icon).IsEmpty();
        await Assert.That(task.Program).IsEqualTo("/opt/ex ample/run");
        await Assert.That(task.MacName).IsEqualTo("Example on Mac");
        await Assert.That(task.BundleIdentifier).IsEqualTo("org.example.mac-app");
    }

    /// <summary>Verifies the icon's path is from the description's folder, and the rest falls back to the app's.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Execute_OfASmallDescription_FallsBack()
    {
        using var folder = new IconFolder();
        var task = Task(folder, folder.Write(FileName, """{ "name": "E", "id": "org.e", "version": "1.0", "icon": "mark.svg" }"""), string.Empty);

        await Assert.That(task.Execute()).IsTrue();
        await Assert.That(task.Icon).IsEqualTo(folder.Combine("mark.svg"));
        await Assert.That(task.Program).IsEqualTo(Example);
        await Assert.That(task.MacName).IsEqualTo("E");
        await Assert.That(task.BundleIdentifier).IsEqualTo("org.e");
    }

    /// <summary>Verifies a description with no version takes the build's numbers for the system's files.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Execute_WithNoVersion_TakesTheBuilds()
    {
        using var folder = new IconFolder();
        var task = Task(folder, folder.Write(FileName, """{ "name": "E", "id": "org.e" }"""), "Windows;MacOS");
        task.BuildVersion = "2.1.0-alpha.3+abc";

        await Assert.That(task.Execute()).IsTrue();
        await Assert.That(task.Version).IsEqualTo("2.1.0");
        await Assert.That(task.DescribedVersion).IsEmpty();
        await Assert.That(await File.ReadAllTextAsync(task.Manifest)).Contains("version=\"2.1.0.0\"");
        await Assert.That(await File.ReadAllTextAsync(task.PropertyList)).Contains("<string>2.1.0</string>");
    }

    /// <summary>Verifies each end point's files are written, and no other's.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Execute_WritesEachEndPointsFiles()
    {
        using var folder = new IconFolder();
        var task = Task(folder, folder.Write(FileName, DescribedApps.Everything), "Linux;Windows;MacOS");

        await Assert.That(task.Execute()).IsTrue();
        await Assert.That(File.Exists(task.Manifest)).IsTrue();
        await Assert.That(File.Exists(task.Registration)).IsTrue();
        await Assert.That(File.Exists(task.PropertyList)).IsTrue();
        await Assert.That(File.Exists(Path.Combine(task.InstallDirectory, "share/applications/org.example.app.desktop"))).IsTrue();
        await Assert.That(task.Execute()).IsTrue();
    }

    /// <summary>Verifies an app that opens nothing has no registry file.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Execute_OfNothingOpened_WritesNoRegistration()
    {
        using var folder = new IconFolder();
        var task = Task(folder, folder.Write(FileName, DescribedApps.Smallest), "Windows");

        await Assert.That(task.Execute()).IsTrue();
        await Assert.That(task.Registration).IsEmpty();
        await Assert.That(task.PropertyList).IsEmpty();
        await Assert.That(task.InstallDirectory).IsEmpty();
    }

    /// <summary>Verifies what is wrong with a file fails the build, at its place.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Execute_OfAWrongDescription_LogsErrors()
    {
        using var folder = new IconFolder();
        var engine = new FakeBuildEngine();
        var task = Task(folder, folder.Write(FileName, "{\n  \"name\": 1\n}"), Linux);
        task.BuildEngine = engine;

        await Assert.That(task.Execute()).IsFalse();
        await Assert.That(engine.Errors).IsNotEmpty();
    }

    /// <summary>Verifies a setting that does nothing is a warning, which does not stop the build.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Execute_OfASettingThatDoesNothing_Warns()
    {
        using var folder = new IconFolder();
        var engine = new FakeBuildEngine();
        var task = Task(folder, folder.Write(FileName, """{ "name": "E", "id": "org.e", "version": "1.0", "macos": { "usageDescriptions": { "camera": "x" } } }"""), "MacOS");
        task.BuildEngine = engine;

        await Assert.That(task.Execute()).IsTrue();
        await Assert.That(engine.Warnings).IsNotEmpty();
    }

    /// <summary>Verifies a file that is not there, and an end point there is none of, are errors.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Execute_OfWhatIsNotThere_LogsAnError()
    {
        using var folder = new IconFolder();
        var engine = new FakeBuildEngine();
        var missing = Task(folder, folder.Combine("none"), Linux);
        missing.BuildEngine = engine;
        var unknown = Task(folder, folder.Write(FileName, DescribedApps.Smallest), "Amiga");
        unknown.BuildEngine = engine;

        await Assert.That(missing.Execute()).IsFalse();
        await Assert.That(unknown.Execute()).IsFalse();
        await Assert.That(engine.Errors.Count).IsEqualTo(BothRuns);
    }

    /// <summary>Verifies a folder where the file belongs is an error.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Execute_OfAFolder_LogsAnError()
    {
        using var folder = new IconFolder();
        var engine = new FakeBuildEngine();
        var task = Task(folder, folder.Root, Linux);
        task.BuildEngine = engine;

        await Assert.That(task.Execute()).IsFalse();
        await Assert.That(engine.Errors).IsNotEmpty();
    }

    /// <summary>Fuzzes the task: a file of any bytes succeeds or fails with an error, and never throws.</summary>
    [Test]
    [Category("Fuzz")]
    public void Execute_AnyFile_NeverThrows()
    {
        using var folder = new IconFolder();
        var file = folder.Combine(FileName);
        Gen.Byte.Array[0, MostBytes].Sample(
            bytes =>
            {
                File.WriteAllBytes(file, bytes);
                _ = Task(folder, file, Linux).Execute();
            },
            iter: FuzzCounts.Iterations,
            threads: 1);
    }

    /// <summary>Makes a task over a description.</summary>
    /// <param name="folder">The test's folder.</param>
    /// <param name="description">The description's path.</param>
    /// <param name="platforms">The end points.</param>
    /// <returns>The task.</returns>
    private static TaskUnderTest Task(IconFolder folder, string description, string platforms) => new()
    {
        BuildEngine = new FakeBuildEngine(),
        DescriptionFile = description,
        Platforms = platforms,
        OutputDirectory = folder.Combine("out"),
        AssemblyName = Example,
    };
}
