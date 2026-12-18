// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Theming;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Linux.Tests;

/// <summary>Checks the KDE colour scheme reader against files the user may not read.</summary>
public sealed class KdeColorSchemePermissionTests
{
    /// <summary>The most bytes of a random file.</summary>
    private const int MostBytes = 200;

    /// <summary>Verifies that a file of any bytes with its read access taken away is refused rather than thrown at the caller.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task TryReadFile_RefusesAFileThatCannotBeRead()
    {
        Skip.When(Environment.IsPrivilegedProcess, "A privileged process reads any file.");
        var folder = Directory.CreateTempSubdirectory("kde-locked");
        try
        {
            var checkedCases = 0;
            Gen.Byte.Array[0, MostBytes].Sample(
                content =>
                {
                    var path = Path.Combine(folder.FullName, $"{Interlocked.Increment(ref checkedCases)}");
                    File.WriteAllBytes(path, content);
                    File.SetUnixFileMode(path, UnixFileMode.None);
                    return !KdeColorScheme.TryReadFile(path, out _);
                },
                iter: FuzzCounts.Iterations);

            await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
        }
        finally
        {
            folder.Delete(true);
        }
    }
}
