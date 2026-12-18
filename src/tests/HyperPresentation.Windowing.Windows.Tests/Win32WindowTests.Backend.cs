// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using HyperPresentation.Platform.Windows.Win32;
using HyperPresentation.Rendering.Cpu;

namespace HyperPresentation.Windowing.Tests;

/// <summary>
/// How a Win32 window treats its backend before it exists and after, and a window Windows would not make. These cases touch no window,
/// so they run on every operating system.
/// </summary>
[SupportedOSPlatform("windows")]
public sealed partial class Win32WindowTests
{
    /// <summary>A window handle as CreateWindowEx returns one.</summary>
    private const nint MadeWindow = 0x1234;

    /// <summary>What the window procedure would find through the handle.</summary>
    private const string HandleTarget = "window";

    /// <summary>A side the backend is resized to.</summary>
    private const int ResizedSide = 4;

    /// <summary>Verifies that a window Windows made is kept, and one it would not make is refused.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Created_KeepsAMadeWindowAndRefusesAFailedOne()
    {
        var self = GCHandle.Alloc(HandleTarget);
        try
        {
            await Assert.That(Win32Window.Created(MadeWindow, self)).IsEqualTo((long)MadeWindow);
        }
        finally
        {
            self.Free();
        }

        await Assert.That(static () => Win32Window.Created(0, GCHandle.Alloc(HandleTarget))).Throws<PlatformNotSupportedException>();
    }

    /// <summary>Verifies that a window with no backend yet refuses to give one and skips resizing and releasing it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task NoBackendYet_IsRefusedAndSkipped()
    {
        Win32Window.Resize(null, new(ResizedSide, ResizedSide));
        Win32Window.Release(null);

        await Assert.That(static () => Win32Window.Opened(null)).Throws<InvalidOperationException>();
    }

    /// <summary>Verifies that a window's backend is given out, resized and released.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Backend_IsGivenResizedAndReleased()
    {
        var backend = new CpuRenderBackend(static (_, _, _) => { });

        var opened = Win32Window.Opened(backend);
        Win32Window.Resize(backend, new(ResizedSide, ResizedSide));
        int width;
        using (var pass = backend.BeginFrame())
        {
            width = pass.Size.Width;
        }

        Win32Window.Release(backend);

        await Assert.That(opened).IsSameReferenceAs(backend);
        await Assert.That(width).IsEqualTo(ResizedSide);
        await Assert.That(backend.IsAlive).IsFalse();
    }
}
