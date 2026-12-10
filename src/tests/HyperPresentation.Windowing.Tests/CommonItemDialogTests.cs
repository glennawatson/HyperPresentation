// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using HyperPresentation.Platform.Windows.Shell;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Checks how the file dialog reads the path the Shell gives. The reads touch no Shell, so they run on every operating system.</summary>
[SupportedOSPlatform("windows")]
public sealed class CommonItemDialogTests
{
    /// <summary>A path as the Shell writes it.</summary>
    private const string Path = @"C:\Users\Someone\Pictures\photo.png";

    /// <summary>Verifies that the path the Shell wrote is read whole.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task PathText_ReadsWhatTheShellWrote()
    {
        var text = Marshal.StringToCoTaskMemUni(Path);
        try
        {
            await Assert.That(CommonItemDialog.PathText(text)).IsEqualTo(Path);
        }
        finally
        {
            Marshal.FreeCoTaskMem(text);
        }
    }

    /// <summary>Verifies that a Shell that wrote no path is reported as an I/O failure.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task PathText_NoText_IsRefused() =>
        await Assert.That(static () => CommonItemDialog.PathText(0)).Throws<IOException>();
}
