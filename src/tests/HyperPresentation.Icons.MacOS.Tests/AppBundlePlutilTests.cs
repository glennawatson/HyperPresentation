// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Icons.MacOS.Tests;

/// <summary>Checks a macOS app bundle's property list with the system's own checker.</summary>
public sealed class AppBundlePlutilTests
{
    /// <summary>Verifies the system's own checker accepts the property list.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Write_PassesPlutil()
    {
        var folder = Directory.CreateTempSubdirectory("hpbundle");
        try
        {
            var program = Path.Combine(folder.FullName, "Example");
            await File.WriteAllTextAsync(program, "program");
            var icon = Path.Combine(folder.FullName, "example.icns");
            await File.WriteAllTextAsync(icon, "icns");
            var bundle = AppBundle.Write(new("org.example.app", "Example & Co", "Example", "1", icon, folder.FullName), CancellationToken.None);

            var start = new ProcessStartInfo("/usr/bin/plutil");
            start.ArgumentList.Add("-lint");
            start.ArgumentList.Add(Path.Combine(bundle, "Contents", "Info.plist"));
#if NET11_0_OR_GREATER
            var status = await Process.RunAsync(start);
            await Assert.That(status.ExitCode).IsEqualTo(0);
#else
            using var checker = Process.Start(start)!;
            await checker.WaitForExitAsync();
            await Assert.That(checker.ExitCode).IsEqualTo(0);
#endif
        }
        finally
        {
            folder.Delete(true);
        }
    }
}
