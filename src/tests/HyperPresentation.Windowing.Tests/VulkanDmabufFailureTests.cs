// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Rendering.Vulkan;
using WaylandNative = HyperPresentation.Platform.Linux.Wayland.NativeMethods;

namespace HyperPresentation.Windowing.Tests;

/// <summary>
/// Checks how a dmabuf chain copes when the GPU refuses one of the calls that make and share its images. Each refusal is a stand-in
/// call passed to the chain, since a working driver does not refuse them. The tests skip where the GPU cannot share images.
/// </summary>
[NotInParallel]
public sealed class VulkanDmabufFailureTests
{
    /// <summary>The width of the chain's images.</summary>
    private const int Width = 32;

    /// <summary>The height of the chain's images.</summary>
    private const int Height = 24;

    /// <summary>Verifies a refused step leaves the chain unusable and hands the window nothing.</summary>
    /// <param name="step">The step the GPU refuses.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(RefusedStep.CreateImage)]
    [Arguments(RefusedStep.Allocate)]
    [Arguments(RefusedStep.BindImageMemory)]
    [Arguments(RefusedStep.GetMemoryFd)]
    public async Task RefusedStep_LeavesTheChainUnusable(RefusedStep step)
    {
        using var context = NewDmabufContext();
        var window = new RecordingDmabufWindow();
        using var chain = new VulkanDmabufChain(context, window, DmabufStandIns.Refusing(context, step));

        chain.Resize(Width, Height);

        await Assert.That(chain.IsUsable).IsFalse();
        await Assert.That(window.Offers).IsEqualTo(0);
    }

    /// <summary>Verifies the trial export a context makes at start fails when the GPU refuses any of its steps.</summary>
    /// <param name="step">The step the GPU refuses.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(RefusedStep.CreateImage)]
    [Arguments(RefusedStep.Allocate)]
    [Arguments(RefusedStep.BindImageMemory)]
    [Arguments(RefusedStep.GetMemoryFd)]
    public async Task TrialExport_FailsWhenAStepIsRefused(RefusedStep step)
    {
        using var context = NewDmabufContext();

        await Assert.That(VulkanDmabufChain.Shares(context, DmabufStandIns.Refusing(context, step))).IsFalse();
        await Assert.That(VulkanDmabufChain.Shares(context)).IsTrue();
    }

    /// <summary>Verifies a chain is made only where the GPU can share images and has vkGetMemoryFdKHR.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Chain_NeedsAGpuThatShares()
    {
        using var context = NewDmabufContext();
        var window = new RecordingDmabufWindow();

        await Assert.That(VulkanDmabufChain.TryCreate(context, window, canExport: false)).IsNull();
        await Assert.That(VulkanDmabufChain.WithGetMemoryFd(context, window, 0)).IsNull();
    }

    /// <summary>Verifies a frame is not copied before the chain has images, or when its size differs from the images'.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Frames_ThatDoNotFit_AreSkipped()
    {
        using var context = NewDmabufContext();
        using var pipelines = new VulkanPipelines(context);
        using var frame = new VulkanFrameTarget(context, pipelines.RenderPass, Width, Height);
        var window = new RecordingDmabufWindow();
        using var chain = VulkanDmabufChain.TryCreate(context, window, canExport: true)!;

        chain.RecordCopy(0, frame);
        chain.Present();
        chain.Resize(Width + 1, Height);
        chain.RecordCopy(0, frame);
        chain.Present();

        await Assert.That(chain.IsUsable).IsTrue();
        await Assert.That(window.Takes).IsEqualTo(0);
    }

    /// <summary>Verifies the descriptors of images the window never took are closed.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task CloseAll_ClosesEveryDescriptor()
    {
        if (!OperatingSystem.IsLinux())
        {
            Skip.Test("Dmabufs are on Linux.");
            return;
        }

        var first = DmabufStandIns.OpenPipe();
        var second = DmabufStandIns.OpenPipe();

        VulkanDmabufChain.CloseAll([new(first.Read, Width, Height, Width, 0), new(second.Write, Width, Height, Width, 0)]);

        // The closed descriptors are checked through the ends the test kept, never by number: tests run in parallel, and a freed
        // number can be handed to another test's descriptor at once.
        var readClosed = DmabufStandIns.ReadEndClosed(first.Write);
        var writeClosed = DmabufStandIns.WriteEndClosed(second.Read);
        _ = WaylandNative.Close(first.Write);
        _ = WaylandNative.Close(second.Read);

        await Assert.That(first.Read).IsGreaterThanOrEqualTo(0);
        await Assert.That(second.Read).IsGreaterThanOrEqualTo(0);
        await Assert.That(readClosed).IsTrue();
        await Assert.That(writeClosed).IsTrue();
    }

    /// <summary>Makes a context whose GPU can share images, or skips the test.</summary>
    /// <returns>The context.</returns>
    private static VulkanContext NewDmabufContext()
    {
        var context = VulkanContext.TryCreate();
        if (context is not { CanExportDmabuf: true })
        {
            context?.Dispose();
            Skip.Test("This GPU cannot share frames as dmabufs.");
            return null!;
        }

        return context;
    }
}
