// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Rendering.Vulkan;
using HyperPresentation.Windowing.Windows;
using WaylandNative = HyperPresentation.Platform.Linux.Wayland.NativeMethods;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Checks how the Wayland window shares GPU images with a compositor, using memory files in place of real GPU images.</summary>
public sealed class WaylandDmabufPoolTests
{
    /// <summary>The width of a test frame.</summary>
    private const int FrameWidth = 64;

    /// <summary>The height of a test frame.</summary>
    private const int FrameHeight = 32;

    /// <summary>The bytes in each line of a test frame.</summary>
    private const int FrameStride = FrameWidth * 4;

    /// <summary>A pair of frames.</summary>
    private const int TwoFrames = 2;

    /// <summary>The most frames the window keeps.</summary>
    private const int MostFrames = 4;

    /// <summary>More frames than the window keeps.</summary>
    private const int TooManyFrames = 6;

    /// <summary>The high half of the modifier that leaves the layout to the driver.</summary>
    private const uint ImplicitHigh = 0x00FFFFFF;

    /// <summary>The name of the request that adds a plane to a GPU buffer.</summary>
    private const string AddRequest = "zwp_linux_buffer_params_v1.add";

    /// <summary>The name of the request that lets go of a params object.</summary>
    private const string DestroyRequest = "zwp_linux_buffer_params_v1.destroy";

    /// <summary>The name of the request that lets go of a buffer.</summary>
    private const string BufferDestroyRequest = "wl_buffer.destroy";

    /// <summary>An object number the window never made.</summary>
    private const uint UnknownObject = 0xFFFFFF00;

    /// <summary>Verifies buffers are asked for, shown, and handed back when the compositor is done with them.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Frames_AreMadeShownAndFreed()
    {
        using var harness = WaylandWindowHarness.Start(new() { HasDmabuf = true });
        IDmabufWindow window = harness.Window;
        await Assert.That(window.TakeFreeFrame()).IsEqualTo(-1);

        var accepted = SetFrames(window, TwoFrames);
        await Assert.That(harness.PumpUntil(() => harness.Events.Any(static found => found.Name == nameof(IPlatformWindow.Exposed)))).IsTrue();
        var first = window.TakeFreeFrame();
        var second = window.TakeFreeFrame();
        var none = window.TakeFreeFrame();
        window.ShowFrame(first);
        await Assert.That(harness.PumpUntil(() => harness.Compositor.Count("wl_surface.commit") > 1)).IsTrue();
        await Assert.That(harness.Flush()).IsTrue();
        var attached = harness.Compositor.Count("wl_surface.attach");
        var again = window.TakeFreeFrame();

        await Assert.That(accepted).IsTrue();
        await Assert.That(first).IsEqualTo(0);
        await Assert.That(second).IsEqualTo(1);
        await Assert.That(none).IsEqualTo(-1);
        await Assert.That(attached).IsGreaterThanOrEqualTo(1);
        await Assert.That(again).IsEqualTo(0);
        await Assert.That(harness.Window.Dmabuf!.IsSettled).IsTrue();
        await Assert.That(harness.Compositor.Count(DestroyRequest)).IsEqualTo(TwoFrames);
    }

    /// <summary>Verifies a window with no GPU buffer support says so, and ignores frames.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Frames_WithoutTheGlobal_AreRefused()
    {
        using var harness = WaylandWindowHarness.Start();
        IDmabufWindow window = harness.Window;
        var frame = NewFrame();

        var accepted = window.SetFrames([frame]);
        window.ShowFrame(0);
        _ = WaylandNative.Close(frame.Descriptor);

        await Assert.That(accepted).IsFalse();
        await Assert.That(window.TakeFreeFrame()).IsEqualTo(-1);
    }

    /// <summary>Verifies a compositor that refuses a buffer leaves the window with no frames to show.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Frames_RefusedByTheCompositor_AreNotShown()
    {
        using var harness = WaylandWindowHarness.Start(new() { HasDmabuf = true, DmabufAnswer = FakeDmabufAnswer.Failed });
        IDmabufWindow window = harness.Window;

        _ = SetFrames(window, 1);
        await Assert.That(harness.PumpUntil(() => harness.Compositor.Count(DestroyRequest) == 1)).IsTrue();

        await Assert.That(window.TakeFreeFrame()).IsEqualTo(-1);
        await Assert.That(harness.Events.Any(static found => found.Name == nameof(IPlatformWindow.Exposed))).IsFalse();
    }

    /// <summary>Verifies a compositor that never answers leaves the buffers pending, and that they are let go without trouble.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Frames_NeverAnswered_StayPending()
    {
        using var harness = WaylandWindowHarness.Start(new() { HasDmabuf = true, DmabufAnswer = FakeDmabufAnswer.Silent });
        IDmabufWindow window = harness.Window;

        _ = SetFrames(window, 1);
        await Assert.That(harness.Flush()).IsTrue();

        await Assert.That(window.TakeFreeFrame()).IsEqualTo(-1);
        await Assert.That(harness.Window.Dmabuf!.IsSettled).IsFalse();
    }

    /// <summary>Verifies frames replaced before the compositor answered are cleaned up when the answers arrive, and that only the newest are used.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Frames_ReplacedBeforeTheAnswer_AreDiscarded()
    {
        using var harness = WaylandWindowHarness.Start(new() { HasDmabuf = true });
        IDmabufWindow window = harness.Window;

        _ = SetFrames(window, 1);
        _ = SetFrames(window, 1);
        await Assert.That(harness.PumpUntil(() => harness.Compositor.Count(DestroyRequest) >= 2)).IsTrue();
        await Assert.That(harness.Flush()).IsTrue();

        await Assert.That(harness.Compositor.Count(BufferDestroyRequest)).IsGreaterThanOrEqualTo(1);
        await Assert.That(window.TakeFreeFrame()).IsEqualTo(0);
    }

    /// <summary>Verifies frames replaced before the compositor refused them are cleaned up when the refusals arrive.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Frames_ReplacedBeforeARefusal_AreDiscarded()
    {
        using var harness = WaylandWindowHarness.Start(new() { HasDmabuf = true, DmabufAnswer = FakeDmabufAnswer.Failed });
        IDmabufWindow window = harness.Window;

        _ = SetFrames(window, 1);
        _ = SetFrames(window, 1);
        await Assert.That(harness.PumpUntil(() => harness.Compositor.Count(DestroyRequest) >= 2)).IsTrue();

        await Assert.That(harness.Compositor.Count(BufferDestroyRequest)).IsEqualTo(0);
        await Assert.That(window.TakeFreeFrame()).IsEqualTo(-1);
    }

    /// <summary>Verifies events for objects that are not buffers, or that are not a release, leave the frames as they are.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Frames_IgnoreEventsThatAreNotARelease()
    {
        using var harness = WaylandWindowHarness.Start(new() { HasDmabuf = true });
        IDmabufWindow window = harness.Window;
        _ = SetFrames(window, 1);
        await Assert.That(harness.PumpUntil(() => harness.Events.Any(static found => found.Name == nameof(IPlatformWindow.Exposed)))).IsTrue();
        var taken = window.TakeFreeFrame();

        // Object 0 matches the empty slots past the frames in use, and an event other than 0 is not a release.
        harness.Compositor.SendTo(0, 0);
        harness.Compositor.SendTo(UnknownObject, 1);
        await Assert.That(harness.Flush()).IsTrue();

        await Assert.That(taken).IsEqualTo(0);
        await Assert.That(window.TakeFreeFrame()).IsEqualTo(-1);
    }

    /// <summary>Verifies the window keeps no more frames than it has room for, and that no frames at all is fine.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Frames_AreLimited()
    {
        using var harness = WaylandWindowHarness.Start(new() { HasDmabuf = true });
        IDmabufWindow window = harness.Window;

        _ = SetFrames(window, TooManyFrames);
        await Assert.That(harness.PumpUntil(() => harness.Compositor.Count(DestroyRequest) == MostFrames)).IsTrue();
        _ = SetFrames(window, 0);

        await Assert.That(harness.Compositor.Count(AddRequest)).IsEqualTo(MostFrames);
    }

    /// <summary>Verifies the layout the compositor lists decides the modifier sent with a buffer.</summary>
    /// <param name="linear">Whether the compositor lists the linear layout.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task Frames_UseTheLayoutTheCompositorLists(bool linear)
    {
        using var harness = WaylandWindowHarness.Start(new() { HasDmabuf = true, DmabufLinear = linear });
        IDmabufWindow window = harness.Window;
        await Assert.That(harness.Flush()).IsTrue();

        _ = SetFrames(window, 1);
        await Assert.That(harness.Flush()).IsTrue();

        var modifierHigh = harness.Compositor.Last(AddRequest)!.Values[4];
        await Assert.That(modifierHigh).IsEqualTo(linear ? 0U : ImplicitHigh);
    }

    /// <summary>Verifies disposing a window that holds frames lets them go.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Dispose_WithFrames_LetsThemGo()
    {
        using var harness = WaylandWindowHarness.Start(new() { HasDmabuf = true });
        IDmabufWindow window = harness.Window;
        _ = SetFrames(window, 1);
        await Assert.That(harness.PumpUntil(() => harness.Compositor.Count(DestroyRequest) == 1)).IsTrue();

        harness.Window.Dispose();

        await Assert.That(window.TakeFreeFrame()).IsEqualTo(-1);
    }

    /// <summary>Makes a frame that is a memory file in place of a GPU image.</summary>
    /// <returns>The frame.</returns>
    private static DmabufFrame NewFrame() => new(WaylandNative.MemfdCreate("hyperpresentation-frame", 0), FrameWidth, FrameHeight, FrameStride, 0);

    /// <summary>Hands the window some frames to make buffers of.</summary>
    /// <param name="window">The window.</param>
    /// <param name="count">How many frames.</param>
    /// <returns>Whether the window took them.</returns>
    private static bool SetFrames(IDmabufWindow window, int count)
    {
        var frames = new DmabufFrame[count];
        for (var i = 0; i < count; i++)
        {
            frames[i] = NewFrame();
        }

        return window.SetFrames(frames);
    }
}
