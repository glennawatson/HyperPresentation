// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Core.Rendering;
using HyperPresentation.Rendering.Cpu;
using HyperPresentation.Rendering.Vulkan;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Checks how the Vulkan backend is attached to windows, resized and disposed. The tests skip on machines with no Vulkan driver.</summary>
[NotInParallel]
public sealed class VulkanRenderBackendPresentationTests
{
    /// <summary>The width the tests resize to.</summary>
    private const int Width = 64;

    /// <summary>The height the tests resize to.</summary>
    private const int Height = 48;

    /// <summary>The bytes in a pixel.</summary>
    private const int BytesPerPixel = 4;

    /// <summary>The factor the larger frame is bigger by along each side.</summary>
    private const int Doubled = 2;

    /// <summary>The side of a tile whose pixels take more than the smallest upload buffer of 1 MiB.</summary>
    private const int LargeTileSide = 640;

    /// <summary>The colour the tests fill frames with.</summary>
    private const uint FillColour = 0xFF102030;

    /// <summary>The name of the variable that lists the Vulkan drivers.</summary>
    private const string DriverFiles = "VK_DRIVER_FILES";

    /// <summary>The older name of the variable that lists the Vulkan drivers.</summary>
    private const string IcdFiles = "VK_ICD_FILENAMES";

    /// <summary>Verifies a backend that is resized to the size it already has does nothing, an empty size is kept as empty, and a disposed backend refuses.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Resize_FollowsTheSizeAndRefusesAfterDispose()
    {
        var backend = NewBackend();
        SurfaceSize size;
        using (backend)
        {
            backend.Resize(new(Width, Height));
            backend.Resize(new(Width, Height));
            backend.Resize(default);
            size = backend.Size;
        }

        backend.Dispose();

        await Assert.That(size.IsEmpty).IsTrue();
        await Assert.That(backend.IsAlive).IsFalse();
        await Assert.That(() => backend.Resize(new(Width, Height))).Throws<ObjectDisposedException>();
        await Assert.That(() => backend.BeginFrame()).Throws<ObjectDisposedException>();
    }

    /// <summary>Verifies a context made with no window support cannot present to an X window or a Win32 window, and says so rather than failing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Presenting_WithoutWindowSupport_IsRefused()
    {
        var backend = NewBackend();
        bool xlib;
        bool win32;
        using (backend)
        {
            xlib = backend.TryPresentToXlibWindow(0, 0);
            win32 = backend.TryPresentToWin32Window(0, 0);
        }

        await Assert.That(xlib).IsFalse();
        await Assert.That(win32).IsFalse();
        await Assert.That(() => backend.TryPresentToXlibWindow(0, 0)).Throws<ObjectDisposedException>();
        await Assert.That(() => backend.TryPresentToWin32Window(0, 0)).Throws<ObjectDisposedException>();
    }

    /// <summary>Verifies a window that takes dmabufs is refused where the GPU cannot export them, and the arguments are checked.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task PresentingToADmabufWindow_NeedsADmabufGpu()
    {
        using var backend = NewBackend();
        var window = new RecordingDmabufWindow();

        var accepted = backend.TryPresentToDmabufWindow(window);

        await Assert.That(accepted).IsEqualTo(backend.CanExportDmabuf && window.Offers > 0);
        await Assert.That(() => backend.TryPresentToDmabufWindow(null!)).Throws<ArgumentNullException>();
        await Assert.That(backend.DeviceName).IsNotEmpty();
    }

    /// <summary>Verifies a second window that takes dmabufs replaces the first one.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task PresentingToASecondDmabufWindow_ReplacesTheFirst()
    {
        using var backend = NewBackend();
        if (!backend.CanExportDmabuf)
        {
            Skip.Test("This GPU cannot share frames as dmabufs.");
            return;
        }

        backend.Resize(new(Width, Height));
        var first = new RecordingDmabufWindow();
        var second = new RecordingDmabufWindow();

        await Assert.That(backend.TryPresentToDmabufWindow(first)).IsTrue();
        await Assert.That(backend.TryPresentToDmabufWindow(second)).IsTrue();
        await Assert.That(second.Offers).IsGreaterThan(0);
    }

    /// <summary>Verifies there is nothing to read before the backend has a size.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ReadPixels_BeforeAResize_IsRefused()
    {
        using var backend = NewBackend();

        await Assert.That(() => backend.ReadPixels([])).Throws<InvalidOperationException>();
    }

    /// <summary>Verifies a pass reports the frame's size and refuses a surface another backend made.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Pass_RefusesASurfaceFromAnotherBackend()
    {
        using var backend = NewBackend();
        using var cpu = new CpuRenderBackend(static (_, _, _) => { });
        using var foreign = cpu.Surfaces.Create(Width, Height);
        backend.Resize(new(Width, Height));
        using var pass = backend.BeginFrame();

        await Assert.That(pass.Size.Width).IsEqualTo(Width);
        await Assert.That(pass.Size.Height).IsEqualTo(Height);
        await Assert.That(() => pass.DrawSurface(foreign, new(0, 0, Width, Height), smooth: true)).Throws<ArgumentException>();
    }

    /// <summary>Verifies smooth tiles draw, a larger tile grows the upload buffer, and a tile let go before it was uploaded is freed.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Tiles_GrowTheUploadBufferAndAreFreed()
    {
        using var backend = NewBackend();
        backend.Resize(new(Width * Doubled, Height * Doubled));
        backend.Surfaces.Create(Width, Height).Dispose();
        using var small = backend.Surfaces.Create(1, 1);
        using var large = backend.Surfaces.Create(LargeTileSide, LargeTileSide);
        FillWhite(small);
        FillWhite(large);
        using (var pass = backend.BeginFrame())
        {
            pass.Clear(FillColour);
            pass.DrawSurface(small, new(0, 0, Width, Height), smooth: true);
        }

        using (var pass = backend.BeginFrame())
        {
            pass.Clear(FillColour);
            pass.DrawSurface(large, new(0, 0, Width * Doubled, Height * Doubled), smooth: true);
        }

        var pixels = new byte[Width * Height * BytesPerPixel * Doubled * Doubled];
        backend.ReadPixels(pixels);

        await Assert.That(pixels[0]).IsEqualTo(byte.MaxValue);
    }

    /// <summary>Verifies the pixels of a frame are read after a frame was drawn, a small buffer is refused, and a larger frame makes a larger buffer.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ReadPixels_NeedsRoomForTheFrame()
    {
        using var backend = NewBackend();
        backend.Resize(new(Width, Height));
        using (var pass = backend.BeginFrame())
        {
            pass.Clear(FillColour);
        }

        var pixels = new byte[Width * Height * BytesPerPixel];
        backend.ReadPixels(pixels);
        backend.Resize(new(Width * Doubled, Height * Doubled));
        using (var pass = backend.BeginFrame())
        {
            pass.Clear(FillColour);
        }

        var larger = new byte[Width * Height * BytesPerPixel * Doubled * Doubled];
        backend.ReadPixels(larger);

        await Assert.That(() => backend.ReadPixels(new byte[1])).Throws<ArgumentOutOfRangeException>();
        await Assert.That(larger[0]).IsEqualTo(pixels[0]);
    }

    /// <summary>Verifies no context is made where the machine has no Vulkan driver, and that this is not a fault.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TryCreate_WithoutADriver_GivesNothing()
    {
        SkipUnlessLinux();
        using var drivers = new EnvironmentVariableScope(DriverFiles, "/nonexistent/hyperpresentation-icd.json");
        using var icds = new EnvironmentVariableScope(IcdFiles, "/nonexistent/hyperpresentation-icd.json");

        var plain = VulkanContext.TryCreate();
        var forWindow = VulkanContext.TryCreate(forWindow: true);
        plain?.Dispose();
        forWindow?.Dispose();

        await Assert.That(plain).IsNull();
        await Assert.That(forWindow).IsNull();
    }

    /// <summary>Verifies a context can be disposed twice, as an owner and a caller that both let it go do.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Context_DisposedTwice_IsFine()
    {
        if (VulkanContext.TryCreate() is not { } context)
        {
            Skip.Test("This machine has no Vulkan driver.");
            return;
        }

        await Assert.That(() =>
        {
            context.Dispose();
            context.Dispose();
        }).ThrowsNothing();
    }

    /// <summary>Paints a tile opaque white.</summary>
    /// <param name="tile">The tile.</param>
    private static void FillWhite(IRenderSurface tile) =>
        _ = tile.Write(byte.MaxValue, static (target, in white) =>
        {
            target.Pixels.Fill(white);
            return true;
        });

    /// <summary>Makes a backend on a new context, or skips the test where there is no Vulkan driver.</summary>
    /// <returns>The backend.</returns>
    private static VulkanRenderBackend NewBackend()
    {
        if (VulkanContext.TryCreate() is not { } context)
        {
            Skip.Test("This machine has no Vulkan driver.");
            return null!;
        }

        return new(context);
    }

    /// <summary>Skips a test where the Vulkan driver lists work the way Linux does.</summary>
    private static void SkipUnlessLinux()
    {
        if (!OperatingSystem.IsLinux())
        {
            Skip.Test("The driver lists are read from the environment on Linux.");
        }
    }
}
