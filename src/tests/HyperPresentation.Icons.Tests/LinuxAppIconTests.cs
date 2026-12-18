// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers.Binary;
using System.Diagnostics;
using System.Text;
using CsCheck;

namespace HyperPresentation.Icons.Tests;

/// <summary>Checks the hicolor icons and the desktop entry, with the desktop's own tools where the machine has them.</summary>
public sealed class LinuxAppIconTests
{
    /// <summary>The app's id in the tests.</summary>
    private const string Id = "org.example.app";

    /// <summary>The offset of the width in a PNG file.</summary>
    private const int PngWidthAt = 16;

    /// <summary>The longest name in a fuzzer.</summary>
    private const int MostName = 20;

    /// <summary>Verifies that the theme holds a PNG of each size under its folder, and the SVG only for a vector source.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Files_AreLaidOutAsTheThemeAsks()
    {
        var vector = Art();
        var files = HicolorIcons.Files(vector, Id, CancellationToken.None);
        var picture = AppIconArt.Read(AppIconArt.Png(vector, HicolorIcons.Sizes()[0], CancellationToken.None), CancellationToken.None);
        var fromPicture = HicolorIcons.Files(picture, Id, CancellationToken.None);

        foreach (var size in HicolorIcons.Sizes())
        {
            var file = files.Single(file => file.Path == $"share/icons/hicolor/{size}x{size}/apps/{Id}.png");

            await Assert.That(BinaryPrimitives.ReadInt32BigEndian(file.Bytes.AsSpan(PngWidthAt))).IsEqualTo(size);
        }

        await Assert.That(files.Count(static file => file.Path == $"share/icons/hicolor/scalable/apps/{Id}.svg")).IsEqualTo(1);
        await Assert.That(fromPicture.Length).IsEqualTo(HicolorIcons.Sizes().Length);
    }

    /// <summary>Verifies the entry's keys and the quoting and escapes of its program and name.</summary>
    /// <param name="program">The program.</param>
    /// <param name="expected">The Exec value.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("example", "example")]
    [Arguments("/opt/my app/100%", "\"/opt/my app/100%%\"")]
    [Arguments("/opt/$a\\b", "\"/opt/\\\\$a\\\\\\\\b\"")]
    public async Task DesktopEntry_QuotesTheProgram(string program, string expected)
    {
        var entry = DesktopEntry.Write(Id, "Two\tparts", program);

        await Assert.That(entry).Contains($"\nExec={expected}\n");
        await Assert.That(entry).Contains("\nName=Two\\tparts\n");
        await Assert.That(entry).Contains($"\nIcon={Id}\n");
        await Assert.That(entry).Contains($"\nStartupWMClass={Id}\n");
    }

    /// <summary>Verifies that an id that cannot name a file is refused.</summary>
    /// <param name="id">The id.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("")]
    [Arguments(".hidden")]
    [Arguments("a/b")]
    [Arguments("with space")]
    public async Task RequireApplicationId_RefusesOtherNames(string id) =>
        await Assert.That(() => DesktopEntry.RequireApplicationId(id)).Throws<ArgumentException>();

    /// <summary>Fuzzes the entry: any name and program stay on their own lines.</summary>
    [Test]
    [Category("Fuzz")]
    public void DesktopEntry_AnyText_KeepsItsSevenLines() =>
        Gen.Select(Gen.String[1, MostName], Gen.String[1, MostName]).Sample(
            static (name, program) =>
            {
                const int Lines = 7;
                var entry = DesktopEntry.Write(Id, name, program);
                if (entry.Count(static character => character == '\n') != Lines)
                {
                    throw new InvalidOperationException("A value broke its line.");
                }
            },
            iter: FuzzCounts.Iterations);

    /// <summary>Verifies that the bake's installed files pass the desktop's own checks of entries and icon themes.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Run_PassesTheDesktopsChecks()
    {
        using var folder = new IconFolder();
        var source = folder.Write("app.svg", IconSamples.Svg(IconSamples.Red));
        var request = new AppIconRequest(source, IconSamples.Linux, folder.Combine("out"), Id, "Example app", "/opt/an example/run");

        var files = AppIconBake.Run(request, CancellationToken.None);
        var entry = Path.Combine(files.InstallDirectory, "share", "applications", $"{Id}.desktop");
        var theme = Path.Combine(files.InstallDirectory, "share", "icons", "hicolor");

        await Assert.That(File.Exists(entry)).IsTrue();
        await Assert.That(await RunAsync("desktop-file-validate", entry)).IsEqualTo(0);
        await Assert.That(await RunAsync("gtk4-update-icon-cache", "--force", "--ignore-theme-index", theme)).IsEqualTo(0);
        await Assert.That(await RunAsync("gtk4-update-icon-cache", "--validate", theme)).IsEqualTo(0);
    }

    /// <summary>Runs a tool of the desktop, and skips the test where the machine does not have it.</summary>
    /// <param name="tool">The tool's name.</param>
    /// <param name="arguments">Its arguments.</param>
    /// <returns>The exit code.</returns>
    private static async Task<int> RunAsync(string tool, params string[] arguments)
    {
        var folders = Environment.GetEnvironmentVariable("PATH")?.Split(Path.PathSeparator) ?? [];
        var path = folders.Select(folder => Path.Combine(folder, tool)).FirstOrDefault(File.Exists);
        Skip.When(path is null, $"{tool} is not on this machine.");
        var start = new ProcessStartInfo(path!);
        foreach (var argument in arguments)
        {
            start.ArgumentList.Add(argument);
        }

#if NET11_0_OR_GREATER
        var status = await Process.RunAsync(start);
        return status.ExitCode;
#else
        using var process = Process.Start(start)!;
        await process.WaitForExitAsync();
        return process.ExitCode;
#endif
    }

    /// <summary>Reads the sample square.</summary>
    /// <returns>The art.</returns>
    private static AppIconArt Art() => AppIconArt.Read(Encoding.UTF8.GetBytes(IconSamples.Svg(IconSamples.Red)), CancellationToken.None);
}
