// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Rendering.Vulkan;
using HyperPresentation.Rendering.Vulkan.Interop;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Rendering;
using LinuxNative = HyperPresentation.Platform.Linux.X11.NativeMethods;

namespace HyperPresentation.Windowing.Tests;

/// <summary>
/// Runs frames, size changes, changes of output and lost windows against the Vulkan backend's swapchain on an X server and its
/// dmabuf chain on a Wayland compositor, and gives its choosing functions any answers a driver could give.
/// </summary>
public sealed class VulkanPresentationFuzzTests
{
    /// <summary>Why a test that needs a window is skipped.</summary>
    private const string NoGpu = "There is no GPU that presents.";

    /// <summary>Why a test that opens a Wayland window is skipped.</summary>
    private const string WaylandOnLinux = "Wayland is on Linux.";

    /// <summary>The most steps in one run.</summary>
    private const int MostSteps = 8;

    /// <summary>The largest side of a window.</summary>
    private const int MostSide = 96;

    /// <summary>The address the tests use for the file descriptor extension name.</summary>
    private const nint FdName = 11;

    /// <summary>The address the tests use for the dmabuf extension name.</summary>
    private const nint DmabufName = 22;

    /// <summary>The address the tests use for the swapchain extension name.</summary>
    private const nint SwapchainName = 33;

    /// <summary>The address the tests use for the foreign queue extension name.</summary>
    private const nint ForeignName = 44;

    /// <summary>The kinds of step.</summary>
    private const int Kinds = 7;

    /// <summary>The runs against real X windows, each of which waits for the X server to show its frames.</summary>
    private const int WindowRuns = 24;

    /// <summary>The frames drawn after a window goes, so the driver reports it lost.</summary>
    private const int FramesAfterLoss = 4;

    /// <summary>The most bytes of a driver's answer.</summary>
    private const int MostBytes = 600;

    /// <summary>The most candidates of a choice.</summary>
    private const int MostCandidates = 4;

    /// <summary>Gets one step of a run: what happens and the size or choice it uses.</summary>
    private static Gen<Step> Steps { get; } = Gen.Select(
        Gen.Int[0, Kinds - 1],
        Gen.Frequency((FuzzCounts.Common, Gen.Int[1, MostSide]), (FuzzCounts.Rare, Gen.Const(0))),
        Gen.Frequency((FuzzCounts.Common, Gen.Int[1, MostSide]), (FuzzCounts.Rare, Gen.Const(0))),
        static (kind, width, height) => new Step(kind, width, height));

    /// <summary>Verifies any run of frames in an X window leaves the backend alive, whatever happens to the window.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyFramesInAnXWindow_LeaveTheBackendAlive()
    {
        using var harness = await X11WindowHarness.StartAsync();
        using var probe = VulkanContext.TryCreate(VulkanSurfaceKind.Xlib);
        Skip.When(probe is null, NoGpu);
        var checkedCases = 0;
        Steps.Array[1, MostSteps].Sample(
            steps =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                return RunXlib(harness, steps);
            },
            iter: WindowRuns,
            threads: 1);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(WindowRuns);
    }

    /// <summary>Verifies any run of frames on any compositor's window keeps the connection usable.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyFramesInAWaylandWindow_KeepTheConnection()
    {
        using var probe = VulkanContext.TryCreate(VulkanSurfaceKind.Xlib);
        Skip.When(probe is null, NoGpu);
        var checkedCases = 0;
        Gen.Select(Gen.Bool, Gen.Bool, Gen.Bool, Steps.Array[1, MostSteps]).Sample(
            (dmabuf, linear, keep, steps) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var harness = WaylandWindowHarness.Start(new() { HasDmabuf = dmabuf, DmabufLinear = linear, KeepBuffers = keep }, RenderBackendPreference.Gpu);
                return RunWayland(harness, steps);
            },
            iter: FuzzCounts.CostlyIterations,
            threads: 1);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Verifies any bytes a driver could report are read, and any candidates give a choice or none.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyDriverAnswers_AreRead()
    {
        var checkedCases = 0;
        var bytes = Gen.Frequency((FuzzCounts.Common, Gen.Const((byte)0)), (FuzzCounts.Common, Gen.Byte[0, 1 + 1 + 1]), (FuzzCounts.Rare, Gen.Byte)).Array[0, MostBytes];
        var chosen = Gen.Select(Gen.Int[-1, MostCandidates], Gen.Bool, Gen.Bool, static (score, shares, presents) => new GpuSelection(1, "GPU", 0, score, shares, presents));
        var candidate = Gen.Select(Gen.Bool, chosen, static (present, gpu) => present ? gpu : default(GpuSelection?));

        // The properties are a fixed structure, long enough for the name at its end.
        var reported = Gen.Byte.Array[MostBytes / (1 + 1), MostBytes];
        Gen.Select(bytes, reported, bytes, candidate.Array[0, MostCandidates], Gen.Int[-MostCandidates, MostCandidates], Gen.UInt[0, (uint)MostCandidates], Gen.UInt[0, (uint)MostCandidates])
            .Sample(
                (families, properties, extensions, candidates, answer, least, most) =>
                {
                    _ = Interlocked.Increment(ref checkedCases);
                    var family = VulkanContext.FindGraphicsFamily(families);
                    var described = VulkanContext.Describe(1, VkConstants.ApiVersion11, families, properties, extensions);
                    var found = VulkanContext.ReadExtensions(extensions);
                    Span<nint> names = stackalloc nint[MostSide];
                    var count = VulkanContext.DeviceExtensionNames(found, names, FdName, DmabufName, SwapchainName, ForeignName);
                    var best = BestScore(candidates);
                    _ = VulkanContext.UpToNull(families);
                    _ = VulkanContext.WindowSurfaceExtension((VulkanSurfaceKind)answer);
                    _ = VulkanSwapchain.IsSupported(answer, least);
                    _ = VulkanSwapchain.IsImageReady(answer);
                    _ = VulkanSwapchain.ChooseFormat(properties);
                    var images = VulkanSwapchain.ImageCount(least, most);
                    return family >= -1 && best > 0 && (described is null || family >= 0) && count <= MostSide && (most == 0 || images <= most);
                },
                iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies a context that cannot present, or a swapchain missing a part, gives nothing and lets go of what it was given.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyMissingPart_MakesNoSwapchain()
    {
        using var harness = await X11WindowHarness.StartAsync();
        using var probe = VulkanContext.TryCreate(VulkanSurfaceKind.Xlib);
        Skip.When(probe is null, NoGpu);
        var checkedCases = 0;
        Gen.Select(Gen.Bool, Gen.Bool).Sample(
            (presents, linux) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var context = VulkanContext.TryCreate(presents ? VulkanSurfaceKind.Xlib : VulkanSurfaceKind.None)!;
                var display = harness.Peer.Display;
                var window = (nuint)harness.Peer.Window;
                if (!context.CanPresent)
                {
                    return VulkanSwapchain.TryCreateForXlib(context, display, window) is null && VulkanSwapchain.TryCreateForWin32(context, 0, 0) is null;
                }

                var refused = VulkanSwapchain.FromSurface(context, 0) is null && VulkanSwapchain.CreateSemaphoreIf(context, wanted: false) == 0;
                refused &= !linux || VulkanSwapchain.Finish(context, VulkanSwapchain.CreateXlibSurface(context, display, window), 0) is null;
                refused &= NeedsWindows(context);
                using var swapchain = VulkanSwapchain.TryCreateForXlib(context, display, window);
                return refused && swapchain?.ReadImages(0) == 0;
            },
            iter: FuzzCounts.CostlyIterations,
            threads: 1);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Verifies that a swapchain that cannot be completed is destroyed, and one can be made again, at any size.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnySwapchain_IsDiscardedWhenIncompleteAndRenewed()
    {
        using var harness = await X11WindowHarness.StartAsync();
        using var context = VulkanContext.TryCreate(VulkanSurfaceKind.Xlib);
        Skip.When(context is null || !context.CanPresent, NoGpu);
        var checkedCases = 0;
        Gen.Select(Gen.Int[0, MostSide], Gen.Int[0, MostSide]).Sample(
            (width, height) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var display = harness.Peer.Display;
                var window = OpenWindow(harness);
                try
                {
                    using var swapchain = VulkanSwapchain.TryCreateForXlib(context!, display, (nuint)window)!;
                    var unbuilt = VulkanSwapchainSettings.Renew(swapchain);
                    swapchain.Resize(width, height);
                    var kept = swapchain.Settle(true);
                    var discarded = !swapchain.Settle(false) && !swapchain.Settle(false);
                    var renewed = VulkanSwapchainSettings.Renew(swapchain);
                    return unbuilt == VkEnums.OutOfDate && kept && discarded && ((width > 0 && height > 0) || renewed == VkEnums.OutOfDate);
                }
                finally
                {
                    _ = LinuxNative.XDestroyWindow(display, window);
                    _ = LinuxNative.XFlush(display);
                }
            },
            iter: FuzzCounts.CostlyIterations,
            threads: 1);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Verifies that a frame of any size is copied to the swapchain, finishes and is presented once.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyFrame_IsCopiedToTheSwapchainAndPresented()
    {
        using var harness = await X11WindowHarness.StartAsync();
        using var context = VulkanContext.TryCreate(VulkanSurfaceKind.Xlib);
        Skip.When(context is null || !context.CanPresent, NoGpu);
        var display = harness.Peer.Display;
        var window = OpenWindow(harness);
        var checkedCases = 0;
        try
        {
            using var resources = new VulkanFrameResources(context!);
            using var swapchain = VulkanSwapchain.TryCreateForXlib(context!, display, (nuint)window)!;
            Gen.Select(Gen.Int[1, MostSide], Gen.Int[1, MostSide]).Sample(
                (width, height) =>
                {
                    _ = Interlocked.Increment(ref checkedCases);
                    resources.Resize(width, height);
                    swapchain.Resize(width, height);
                    var began = resources.Commands.Begin();
                    swapchain.RecordCopy(resources.Commands.Buffer, resources.Target);
                    var sync = swapchain.Sync;
                    var finished = resources.Commands.SubmitAndWait(sync);
                    swapchain.Present();
                    return began && finished && (sync.Wait == 0) == (sync.Signal == 0) && swapchain.Sync == default;
                },
                iter: FuzzCounts.CostlyIterations,
                threads: 1);
        }
        finally
        {
            _ = LinuxNative.XDestroyWindow(display, window);
            _ = LinuxNative.XFlush(display);
        }

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Draws a frame with a few shapes.</summary>
    /// <param name="backend">The backend.</param>
    /// <param name="step">The step, whose sides place them.</param>
    private static void Draw(IRenderBackend backend, Step step)
    {
        using var pass = backend.BeginFrame();
        pass.Clear(0xFF202020);
        pass.FillRect(new(0, 0, step.Width, step.Height), 0xFFAA5533);
    }

    /// <summary>Runs steps against a backend presenting to a window of its own.</summary>
    /// <param name="harness">The X server.</param>
    /// <param name="steps">The steps.</param>
    /// <returns><see langword="true"/> when the backend survived them.</returns>
    private static bool RunXlib(X11WindowHarness harness, Step[] steps)
    {
        var display = harness.Peer.Display;
        var window = OpenWindow(harness);
        var lost = false;
        try
        {
            using var context = VulkanContext.TryCreate(VulkanSurfaceKind.Xlib)!;
            using var backend = new VulkanRenderBackend(context);
            _ = backend.TryPresentToXlibWindow(display, (nuint)window);
            backend.Resize(new(MostSide, MostSide));
            foreach (var step in steps)
            {
                switch (step.Kind)
                {
                    case 0:
                    {
                        backend.Resize(new(step.Width, step.Height));
                        break;
                    }

                    case 1 when !lost:
                    {
                        _ = backend.TryPresentToXlibWindow(display, (nuint)window);
                        break;
                    }

                    case 1 + 1 when !lost:
                    {
                        lost = true;
                        Lose(display, window, backend, step);
                        break;
                    }

                    // The window system changes the size before the app learns of it, so the swapchain is out of date.
                    case 1 + 1 + 1 + 1 when !lost:
                    {
                        Outgrow(display, window, backend, step);
                        break;
                    }

                    // Before the first size there is no frame to read.
                    case 1 + 1 + 1 when !backend.Size.IsEmpty:
                    {
                        var pixels = new byte[backend.Size.Width * backend.Size.Height * sizeof(uint)];
                        backend.ReadPixels(pixels);
                        break;
                    }

                    default:
                    {
                        Draw(backend, step);
                        break;
                    }
                }
            }

            return backend.IsAlive;
        }
        finally
        {
            if (!lost)
            {
                _ = LinuxNative.XDestroyWindow(display, window);
                _ = LinuxNative.XFlush(display);
            }
        }
    }

    /// <summary>Chooses a GPU, or learns that none can draw.</summary>
    /// <param name="candidates">The GPUs.</param>
    /// <returns>The chosen score, or 1 when none was chosen and none had a score.</returns>
    private static int BestScore(GpuSelection?[] candidates)
    {
        try
        {
            return VulkanContext.Best(candidates).Score;
        }
        catch (PlatformNotSupportedException)
        {
            return Array.Exists(candidates, static one => one is { Score: > 0 }) ? 0 : 1;
        }
    }

    /// <summary>Asks a loader that is not the Windows one for a Windows swapchain.</summary>
    /// <param name="context">A context that presents.</param>
    /// <returns><see langword="true"/> when the loader has no such entry point.</returns>
    private static bool NeedsWindows(VulkanContext context)
    {
        try
        {
            VulkanSwapchain.TryCreateForWin32(context, 0, 0)?.Dispose();
            return false;
        }
        catch (EntryPointNotFoundException)
        {
            return true;
        }
    }

    /// <summary>Makes a window of its own for a run.</summary>
    /// <param name="harness">The X server.</param>
    /// <returns>The window.</returns>
    private static nint OpenWindow(X11WindowHarness harness)
    {
        var display = harness.Peer.Display;
        var window = LinuxNative.XCreateSimpleWindow(display, harness.Peer.Root, 0, 0, MostSide, MostSide, 0, 0, 0);
        _ = LinuxNative.XMapWindow(display, window);
        _ = LinuxNative.XFlush(display);
        return window;
    }

    /// <summary>Destroys the window under the backend, then draws until the driver reports it lost.</summary>
    /// <param name="display">The display.</param>
    /// <param name="window">The window.</param>
    /// <param name="backend">The backend.</param>
    /// <param name="step">The step, whose sides place the shapes.</param>
    private static void Lose(nint display, nint window, VulkanRenderBackend backend, Step step)
    {
        _ = LinuxNative.XDestroyWindow(display, window);
        _ = LinuxNative.XFlush(display);
        for (var frame = 0; frame < FramesAfterLoss; frame++)
        {
            Draw(backend, step);
        }
    }

    /// <summary>Changes the window's size before the backend learns of it, then draws, so the swapchain is out of date.</summary>
    /// <param name="display">The display.</param>
    /// <param name="window">The window.</param>
    /// <param name="backend">The backend.</param>
    /// <param name="step">The step, whose sides are the new size.</param>
    private static void Outgrow(nint display, nint window, VulkanRenderBackend backend, Step step)
    {
        _ = LinuxNative.XResizeWindow(display, window, (uint)step.Width + 1, (uint)step.Height + 1);
        _ = LinuxNative.XFlush(display);
        Draw(backend, step);
        Draw(backend, step);
    }

    /// <summary>Runs steps against a window on the fake compositor.</summary>
    /// <param name="harness">The compositor and window.</param>
    /// <param name="steps">The steps.</param>
    /// <returns><see langword="true"/> when the connection stayed usable.</returns>
    private static bool RunWayland(WaylandWindowHarness harness, Step[] steps)
    {
        var connected = true;
        foreach (var step in steps)
        {
            if (step.Kind == 0)
            {
                harness.Compositor.SendConfigure(step.Width, step.Height, []);
                connected &= harness.Flush();
            }
            else
            {
                Draw(harness.Window.Backend, step);
                connected &= harness.Flush();
            }
        }

        return connected;
    }

    /// <summary>One step of a run.</summary>
    /// <param name="Kind">What happens.</param>
    /// <param name="Width">A width.</param>
    /// <param name="Height">A height.</param>
    private sealed record Step(int Kind, int Width, int Height);
}
