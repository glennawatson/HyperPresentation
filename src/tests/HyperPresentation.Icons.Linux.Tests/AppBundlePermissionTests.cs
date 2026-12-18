// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Icons.Linux.Tests;

/// <summary>Checks the file modes of a macOS app bundle written on a system that has them.</summary>
public sealed class AppBundlePermissionTests
{
    /// <summary>The program's file name.</summary>
    private const string Program = "Example";

    /// <summary>Verifies the program in the bundle may still be started.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Write_KeepsTheProgramExecutable()
    {
        var folder = Directory.CreateTempSubdirectory("hpbundle");
        try
        {
            var program = Path.Combine(folder.FullName, Program);
            await File.WriteAllTextAsync(program, "program");
            File.SetUnixFileMode(program, UnixFileMode.UserRead | UnixFileMode.UserExecute);
            var icon = Path.Combine(folder.FullName, "example.icns");
            await File.WriteAllTextAsync(icon, "icns");

            var bundle = AppBundle.Write(new("org.example.app", "Example", Program, "1", icon, folder.FullName), CancellationToken.None);

            var mode = File.GetUnixFileMode(Path.Combine(bundle, "Contents", "MacOS", Program));
            await Assert.That(mode & UnixFileMode.UserExecute).IsEqualTo(UnixFileMode.UserExecute);
        }
        finally
        {
            folder.Delete(true);
        }
    }
}
