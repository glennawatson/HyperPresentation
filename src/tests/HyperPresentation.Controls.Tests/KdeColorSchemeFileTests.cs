// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Theming;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks that colour scheme files are found and read from disk, and what is made of files that cannot be.</summary>
[NotInParallel]
public sealed class KdeColorSchemeFileTests
{
    /// <summary>A scheme file with a name and a dark window.</summary>
    private const string Scheme = "[General]\nName=From file\n[Colors:Window]\nBackgroundNormal=5,5,5\n";

    /// <summary>Verifies that a file is read into a palette, and a missing or empty path is refused.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TryReadFile_ReadsAFileAndRefusesMissingOnes()
    {
        var path = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
        await File.WriteAllTextAsync(path, Scheme);
        try
        {
            var read = KdeColorScheme.TryReadFile(path, out var palette);
            var missing = KdeColorScheme.TryReadFile($"{path}.missing", out var none);
            var empty = KdeColorScheme.TryReadFile(string.Empty, out _);

            await Assert.That(read).IsTrue();
            await Assert.That(palette.Name).IsEqualTo("From file");
            await Assert.That(palette.IsDark).IsTrue();
            await Assert.That(missing).IsFalse();
            await Assert.That(none).IsEqualTo(BreezePalettes.Light);
            await Assert.That(empty).IsFalse();
        }
        finally
        {
            File.Delete(path);
        }
    }

    /// <summary>Verifies that a file another process holds open is refused rather than thrown at the caller.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TryReadFile_RefusesAFileHeldOpen()
    {
        var path = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
        await File.WriteAllTextAsync(path, Scheme);
        try
        {
            await using var held = new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None);

            var read = KdeColorScheme.TryReadFile(path, out _);

            await Assert.That(read).IsFalse();
        }
        finally
        {
            File.Delete(path);
        }
    }

    /// <summary>Verifies that a file the user may not read is refused rather than thrown at the caller.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TryReadFile_RefusesAFileThatCannotBeRead()
    {
        if (OperatingSystem.IsWindows())
        {
            Skip.Test("Windows has no file mode to take read access away with.");
            return;
        }

        var path = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
        await File.WriteAllTextAsync(path, Scheme);
        try
        {
            File.SetUnixFileMode(path, UnixFileMode.None);

            var read = KdeColorScheme.TryReadFile(path, out _);

            await Assert.That(read).IsFalse();
        }
        finally
        {
            File.Delete(path);
        }
    }

    /// <summary>Verifies that the user's file is looked for under the configuration folder when one is set, and under the home folder when it is not.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task UserGlobalsPath_FollowsTheConfigFolder()
    {
        const string reader = "/home/reader";
        const string globals = "kdeglobals";
        var custom = KdeColorScheme.UserGlobalsPath("/custom/config", reader);
        var home = KdeColorScheme.UserGlobalsPath(string.Empty, reader);
        var nowhere = KdeColorScheme.UserGlobalsPath(null, null);
        var current = KdeColorScheme.UserGlobalsPath();

        await Assert.That(custom).IsEqualTo(Path.Combine("/custom/config", globals));
        await Assert.That(home).IsEqualTo(Path.Combine(reader, ".config", globals));
        await Assert.That(nowhere).IsEmpty();
        await Assert.That(current.Length == 0 || current.EndsWith(globals, StringComparison.Ordinal)).IsTrue();
    }
}
