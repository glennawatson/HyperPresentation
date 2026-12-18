// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Icons;
using HyperPresentation.Testing.Cocoa;

namespace HyperPresentation.Platform.MacOS.Tests;

/// <summary>Checks that macOS accepts the app bundles the build and the library write.</summary>
public sealed class MacAppBundleTests
{
    /// <summary>The icon the build makes for the window program, named for its app id.</summary>
    private const string WindowProgramIcon = "com.glennawatson.hyperpresentation.cocoawindowrun.icns";

    /// <summary>The property that names a bundle's icon.</summary>
    private const string IconProperty = "CFBundleIconFile";

    /// <summary>The folder of a bundle's contents.</summary>
    private const string Contents = "Contents";

    /// <summary>Verifies the window program's bundle, as the build writes it, names the icon, and AppKit reads it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TheBuildsBundle_HoldsTheAppIcon()
    {
        var bundle = WindowProgramBundle();
        var icon = Path.Combine(bundle, Contents, "Resources", WindowProgramIcon);

        await Assert.That(await LintAsync(bundle)).IsEqualTo(0);
        await Assert.That(await MainThread.RunAsync(() => ReadInfoValue(bundle, "LSMinimumSystemVersion"))).IsEqualTo("26.0");
        await Assert.That(await MainThread.RunAsync(() => ReadInfoValue(bundle, IconProperty))).IsEqualTo(WindowProgramIcon);
        await Assert.That(await MainThread.RunAsync(() => Draws(icon))).IsTrue();
    }

    /// <summary>Verifies the system accepts a bundle written for any program.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task OurBundle_IsReadByTheSystem()
    {
        const string Name = "Example";
        var folder = Directory.CreateTempSubdirectory("hpbundle").FullName;
        try
        {
            File.Copy("/usr/bin/true", Path.Combine(folder, Name));
            var source = Path.Combine(WindowProgramBundle(), Contents, "Resources", WindowProgramIcon);
            var request = new AppBundleRequest("org.example.app", Name, Name, "1.2.3", source, folder);

            var bundle = AppBundle.Write(request, CancellationToken.None);

            await Assert.That(await LintAsync(bundle)).IsEqualTo(0);
            await Assert.That(await MainThread.RunAsync(() => ReadInfoValue(bundle, "CFBundleIdentifier"))).IsEqualTo("org.example.app");
            await Assert.That(await MainThread.RunAsync(() => ReadInfoValue(bundle, IconProperty))).IsEqualTo(WindowProgramIcon);
            await Assert.That(await MainThread.RunAsync(() => Program(bundle))).EndsWith($"{Contents}/MacOS/{Name}");
        }
        finally
        {
            Directory.Delete(folder, true);
        }
    }

    /// <summary>Gets the window program's app bundle, three folders above the program inside it.</summary>
    /// <returns>The bundle's folder.</returns>
    private static string WindowProgramBundle() => Path.GetFullPath(Path.Combine(CocoaWindowRunPath.Program, "..", "..", ".."));

    /// <summary>Runs the system's property list checker over a bundle's list.</summary>
    /// <param name="bundle">The bundle.</param>
    /// <returns>The checker's exit code.</returns>
    private static Task<int> LintAsync(string bundle) => RunAsync("/usr/bin/plutil", "-lint", Path.Combine(bundle, Contents, "Info.plist"));

    /// <summary>Runs a system tool over a file.</summary>
    /// <param name="tool">The tool.</param>
    /// <param name="option">Its option.</param>
    /// <param name="path">The file.</param>
    /// <returns>The tool's exit code.</returns>
    private static async Task<int> RunAsync(string tool, string option, string path)
    {
        var start = new ProcessStartInfo(tool);
        start.ArgumentList.Add(option);
        start.ArgumentList.Add(path);
#if NET11_0_OR_GREATER
        var status = await Process.RunAsync(start).ConfigureAwait(false);
        return status.ExitCode;
#else
        using var checker = Process.Start(start)!;
        await checker.WaitForExitAsync().ConfigureAwait(false);
        return checker.ExitCode;
#endif
    }

    /// <summary>Reads a value of a bundle's property list as AppKit sees it.</summary>
    /// <param name="bundle">The bundle.</param>
    /// <param name="property">The property's name.</param>
    /// <returns>The value's text, or empty.</returns>
    private static string ReadInfoValue(string bundle, string property)
    {
        using var loaded = NSBundle.FromPath(bundle);
        return loaded.ObjectForInfoDictionary(property) ?? string.Empty;
    }

    /// <summary>Gets the program the system would start for a bundle.</summary>
    /// <param name="bundle">The bundle.</param>
    /// <returns>The program's path, or empty.</returns>
    private static string Program(string bundle)
    {
        using var loaded = NSBundle.FromPath(bundle);
        return loaded.ExecutablePath ?? string.Empty;
    }

    /// <summary>Tells whether AppKit reads an icon file.</summary>
    /// <param name="icon">The file.</param>
    /// <returns><see langword="true"/> when it does.</returns>
    private static bool Draws(string icon)
    {
        using var image = new NSImage(icon);
        return image.IsValid;
    }
}
