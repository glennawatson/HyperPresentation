// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Rendering.Vulkan;
using HyperPresentation.Rendering.Vulkan.Interop;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Rendering;
using VulkanNative = HyperPresentation.Rendering.Vulkan.Interop.NativeMethods;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Drives the dmabuf chain and its device calls over any sizes, frame indices and refused steps, with stand-in exports.</summary>
public sealed class VulkanDmabufChainFuzzTests
{
    /// <summary>Why a test is skipped with no driver.</summary>
    private const string NoDriver = "This machine has no Vulkan driver.";

    /// <summary>Why a test is skipped where there are no pipes.</summary>
    private const string NeedsPipes = "The stand-in descriptors are Linux pipes.";

    /// <summary>The largest side of a frame.</summary>
    private const int MostSide = 32;

    /// <summary>The frames of a chain.</summary>
    private const int ChainFrames = 3;

    /// <summary>The bytes of a pixel.</summary>
    private const int BytesPerPixel = 4;

    /// <summary>The most steps of a run.</summary>
    private const int MostSteps = 5;

    /// <summary>The size of a structure given to Vulkan.</summary>
    private const int StructSize = 48;

    /// <summary>The structure type of an export allocation.</summary>
    private const uint ExportMemoryAllocateType = 1_000_072_002;

    /// <summary>The structure type of a descriptor request.</summary>
    private const uint MemoryGetFdType = 1_000_074_002;

    /// <summary>The dmabuf handle type.</summary>
    private const uint DmabufHandle = 0x200;

    /// <summary>The bytes of the exported memory.</summary>
    private const int ExportBytes = 4096;

    /// <summary>Verifies that only a sized window that takes the frames is usable, and only a frame it has is shown.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyRunOfFrames_ShowsOnlyFramesTheWindowHas()
    {
        if (VulkanContext.TryCreate() is not { } context)
        {
            Skip.Test(NoDriver);
            return;
        }

        using var owner = context;
        using var pipelines = new VulkanPipelines(context);
        using var commands = new VulkanFrameCommands(context);
        var checkedCases = 0;
        var side = Gen.Int[-2, MostSide];
        Gen.Select(side, side, Gen.Int[-2, ChainFrames + 1], Gen.Bool, static (width, height, index, accepts) => new Step(width, height, index, accepts))
            .Array[1, MostSteps]
            .Sample(
                steps =>
                {
                    _ = Interlocked.Increment(ref checkedCases);
                    var window = new ScriptedDmabufWindow();
                    IDmabufCalls calls = new StandInDmabufCalls(null);
                    using var chain = new VulkanDmabufChain(context, window, calls);
                    return Array.TrueForAll(steps, step => Run(context, pipelines, commands, chain, window, step));
                },
                iter: FuzzCounts.CostlyIterations,
                threads: 1);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Verifies that a chain or a trial refused at any step shares nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyRefusedStep_SharesNothing()
    {
        if (VulkanContext.TryCreate() is not { } context)
        {
            Skip.Test(NoDriver);
            return;
        }

        using var owner = context;
        var checkedCases = 0;
        Gen.Select(Gen.Int[1, MostSide], Gen.Int[1, MostSide], Gen.Enum<RefusedStep>().Nullable()).Sample(
            (width, height, step) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var window = new ScriptedDmabufWindow();
                var calls = new StandInDmabufCalls(step);
                using var chain = new VulkanDmabufChain(context, window, calls);
                chain.Resize(width, height);
                var shares = VulkanDmabufSharing.TrialShare(context, calls);
                var exports = VulkanDmabufChain.Shares(context, calls);
                return chain.IsUsable == (step is null) && window.Offers == (step is null ? 1 : 0) && shares == (step is null)
                    && exports == (VulkanDmabufChain.CanExportImages(context) && step is null) && VulkanDmabufImages.SharesWhenExportable(true, context, calls) == (step is null);
            },
            iter: FuzzCounts.CostlyIterations,
            threads: 1);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Verifies that an API older than 1.1 can never export, whatever the GPU.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyOldApi_NeverExports()
    {
        var checkedCases = 0;
        Gen.UInt[0, VkConstants.ApiVersion11 - 1].Sample(
            version =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                return !VulkanDmabufImages.QueryExport(0, version, drmFormatModifier: false);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that the driver's export call gives a descriptor or fails, and says so when the driver has none.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task ExportThroughTheDriver_GivesADescriptorOrSaysItCannot()
    {
        if (VulkanContext.TryCreate() is not { } context)
        {
            Skip.Test(NoDriver);
            return;
        }

        using var owner = context;
        var function = VulkanMemoryFdFunction.Find(context);
        var missing = new DmabufCalls(default);

        await Assert.That(() => missing.GetMemoryFd(context.LogicalDevice, new byte[StructSize], out _)).Throws<PlatformNotSupportedException>();

        // A device can offer the export functions and still be unable to export: a software driver without the kernel's buffer device
        // refuses the allocation. The context learns which by trying once.
        if (!context.CanExportDmabuf)
        {
            await Assert.That(VulkanDmabufChain.Shares(context)).IsFalse();
            return;
        }

        var calls = new DmabufCalls(function);
        var memory = Export(context, calls);
        var descriptor = GiveDescriptor(context, calls, memory);
        VulkanNative.FreeMemory(context.Device, memory.Value);

        await Assert.That(descriptor).IsGreaterThanOrEqualTo(-1);
        if (descriptor >= 0)
        {
            VulkanDmabufChain.CloseAll([new(descriptor, 1, 1, BytesPerPixel, 0)]);
        }
    }

    /// <summary>Allocates memory the driver may export.</summary>
    /// <param name="context">The context.</param>
    /// <param name="calls">The calls.</param>
    /// <returns>The memory.</returns>
    private static VkDeviceMemory Export(VulkanContext context, DmabufCalls calls)
    {
        Span<byte> export = stackalloc byte[StructSize];
        var writer = new VkWriter(export);
        writer.U32(ExportMemoryAllocateType);
        writer.Pointer(0);
        writer.U32(DmabufHandle);
        using var buffer = new VulkanBuffer(context, ExportBytes, VkEnums.BufferUsageTransferDestination);
        Span<byte> requirements = stackalloc byte[VkEnums.MemoryRequirementsSize];
        VulkanNative.GetBufferMemoryRequirements(context.Device, buffer.Handle, requirements);
        return calls.Allocate(context, requirements, VkWriter.AddressOf(export));
    }

    /// <summary>Asks the driver for a descriptor of memory.</summary>
    /// <param name="context">The context.</param>
    /// <param name="calls">The calls.</param>
    /// <param name="memory">The memory.</param>
    /// <returns>The descriptor, or -1 when the driver refused.</returns>
    private static int GiveDescriptor(VulkanContext context, DmabufCalls calls, VkDeviceMemory memory)
    {
        Span<byte> info = stackalloc byte[StructSize];
        var writer = new VkWriter(info);
        writer.U32(MemoryGetFdType);
        writer.Pointer(0);
        writer.U64(memory.Value);
        writer.U32(DmabufHandle);
        return calls.GetMemoryFd(context.LogicalDevice, info, out var descriptor) == VkConstants.Success ? descriptor : -1;
    }

    /// <summary>Resizes the chain, copies one frame into the window and checks what it was shown.</summary>
    /// <param name="context">The context.</param>
    /// <param name="pipelines">The pipelines, for the frame's render pass.</param>
    /// <param name="commands">The commands.</param>
    /// <param name="chain">The chain.</param>
    /// <param name="window">The window.</param>
    /// <param name="step">The step.</param>
    /// <returns>Whether the chain and window agree with the step.</returns>
    private static bool Run(VulkanContext context, VulkanPipelines pipelines, VulkanFrameCommands commands, VulkanDmabufChain chain, ScriptedDmabufWindow window, Step step)
    {
        window.Accepts = step.Accepts;
        window.FreeFrame = step.Index;
        var size = new SurfaceSize(step.Width, step.Height);
        chain.Resize(size.Width, size.Height);
        var usable = !size.IsEmpty && step.Accepts;
        return chain.IsUsable == usable && (size.IsEmpty || OffersFrames(window, size)) && ShowsOneFrame(context, pipelines, commands, chain, window, size, usable);
    }

    /// <summary>Copies a frame into the window and presents it twice.</summary>
    /// <param name="context">The context.</param>
    /// <param name="pipelines">The pipelines, for the frame's render pass.</param>
    /// <param name="commands">The commands.</param>
    /// <param name="chain">The chain.</param>
    /// <param name="window">The window.</param>
    /// <param name="size">The window's size.</param>
    /// <param name="usable">Whether the chain can show frames.</param>
    /// <returns>Whether the window was shown the free frame once, or nothing.</returns>
    private static bool ShowsOneFrame(
        VulkanContext context,
        VulkanPipelines pipelines,
        VulkanFrameCommands commands,
        VulkanDmabufChain chain,
        ScriptedDmabufWindow window,
        SurfaceSize size,
        bool usable)
    {
        var shownBefore = window.Shown.Count;
        using var frame = new VulkanFrameTarget(context, pipelines.RenderPass, Math.Max(1, size.Width), Math.Max(1, size.Height));
        if (!commands.Begin())
        {
            return false;
        }

        chain.RecordCopy(commands.Buffer, frame);
        var ran = commands.SubmitAndWait(chain.Sync);
        chain.Present();
        chain.Present();
        var expected = usable && window.FreeFrame is >= 0 and < ChainFrames ? 1 : 0;
        return ran && window.Shown.Count - shownBefore == expected && (expected == 0 || window.Shown[^1] == window.FreeFrame);
    }

    /// <summary>Checks the frames of the last offer fit the window.</summary>
    /// <param name="window">The window.</param>
    /// <param name="size">The window's size.</param>
    /// <returns>Whether they do.</returns>
    private static bool OffersFrames(ScriptedDmabufWindow window, SurfaceSize size) =>
        window.Frames.Length == ChainFrames
        && Array.TrueForAll(window.Frames, frame => frame.Width == size.Width && frame.Height == size.Height && frame.Stride >= size.Width * BytesPerPixel);

    /// <summary>A step of a run: a new size, then a frame copied to the window.</summary>
    /// <param name="Width">The width of the window.</param>
    /// <param name="Height">The height of the window.</param>
    /// <param name="Index">The frame the window says is free.</param>
    /// <param name="Accepts">Whether the window takes the frames.</param>
    private sealed record Step(int Width, int Height, int Index, bool Accepts);
}
