// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers.Binary;
using CsCheck;
using HyperPresentation.Rendering.Vulkan;
using HyperPresentation.Rendering.Vulkan.Interop;
using HyperPresentation.Testing;
using VulkanNative = HyperPresentation.Rendering.Vulkan.Interop.NativeMethods;

namespace HyperPresentation.Windowing.Tests;

/// <summary>
/// Drives the Vulkan buffers, images, barriers, copies, frame commands, pipelines, descriptor sets and layers over any sizes, and
/// checks that pixels come back from the GPU as they went in.
/// </summary>
public sealed class VulkanResourceFuzzTests
{
    /// <summary>Why a test is skipped with no driver.</summary>
    private const string NoDriver = "This machine has no Vulkan driver.";

    /// <summary>The largest side of an image.</summary>
    private const int MostSide = 32;

    /// <summary>The bytes of a pixel.</summary>
    private const int BytesPerPixel = 4;

    /// <summary>The most descriptor sets past one pool.</summary>
    private const int MostExtraSets = 8;

    /// <summary>The most memory types a table lists.</summary>
    private const int MostTypes = 32;

    /// <summary>The most property bits.</summary>
    private const int MostProperties = 31;

    /// <summary>The bytes of a memory type table.</summary>
    private const int TableBytes = 520;

    /// <summary>The bytes of a memory type.</summary>
    private const int TypeBytes = 8;

    /// <summary>The first word of SPIR-V code.</summary>
    private const uint SpirvMagic = 0x07230203;

    /// <summary>Gets a side of an image.</summary>
    private static Gen<int> Side => Gen.Int[1, MostSide];

    /// <summary>Gets the change that readies a new image to be written.</summary>
    private static ImageTransition ToDestination =>
        new(VkEnums.LayoutUndefined, VkEnums.LayoutTransferDestination, 0, VkEnums.AccessTransferWrite, VkEnums.StageTopOfPipe, VkEnums.StageTransfer);

    /// <summary>Gets the change that readies a written image to be read.</summary>
    private static ImageTransition ToSource => new(
        VkEnums.LayoutTransferDestination,
        VkEnums.LayoutTransferSource,
        VkEnums.AccessTransferWrite,
        VkEnums.AccessTransferRead,
        VkEnums.StageTransfer,
        VkEnums.StageTransfer);

    /// <summary>Verifies that pixels copied through GPU images, by copy and by same-size blit, come back unchanged.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyPixels_ComeBackFromTheGpuUnchanged()
    {
        if (VulkanContext.TryCreate() is not { } context)
        {
            Skip.Test(NoDriver);
            return;
        }

        using var owner = context;
        using var commands = new VulkanFrameCommands(context);
        var signal = VulkanSwapchain.CreateSemaphoreIf(context, true);
        var checkedCases = 0;
        Gen.Select(Side, Side, Gen.Byte.Array[MostSide * MostSide * BytesPerPixel], Gen.Bool).Sample(
            (width, height, noise, blit) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var pixels = noise.AsSpan(0, width * height * BytesPerPixel);
                return RoundTrips(context, commands, new(width, height, width, height), pixels, blit, signal);
            },
            iter: FuzzCounts.CostlyIterations,
            threads: 1);
        VulkanNative.DestroySemaphore(context.Device, signal);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Verifies that any run of descriptor sets, past one pool, is given out once each and freed once each.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyNumberOfSets_AreEachFreedOnce()
    {
        if (VulkanContext.TryCreate() is not { } context)
        {
            Skip.Test(NoDriver);
            return;
        }

        using var owner = context;
        var checkedCases = 0;
        Gen.Select(Gen.Int[0, MostExtraSets], Side, Side).Sample(
            (extra, width, height) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var pipelines = new VulkanPipelines(context);
                using var layer = new VulkanLayer(context, pipelines, width, height);
                var count = (int)VulkanPipelines.MaxTiles + extra;
                var sets = new ulong[count];
                for (var i = 0; i < count; i++)
                {
                    sets[i] = VulkanDescriptors.Allocate(context, pipelines);
                }

                VulkanDescriptors.Write(context, sets[^1], pipelines.LinearSampler, layer.Target.Image.View);
                var distinct = new HashSet<ulong>(sets).Count == count && !sets.Contains(layer.Set);
                VulkanDescriptors.Free(context, pipelines, sets[0], sets[^1]);
                for (var i = 1; i < count - 1; i++)
                {
                    VulkanDescriptors.Free(context, pipelines, sets[i]);
                }

                // Whether a second pool was made is the driver's choice: it may give out more sets than a pool was made for.
                var freed = !Array.Exists(sets, set => pipelines.TakePoolOf(set, out _));
                return distinct && freed && layer.Target.Width == width && layer.Target.Height == height
                    && pipelines.TilePipeline != pipelines.SolidPipeline && pipelines.NearestSampler != pipelines.LinearSampler;
            },
            iter: FuzzCounts.CostlyIterations,
            threads: 1);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Verifies that the memory type chosen is the first that is both allowed and has every asked for property.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyMemoryTable_GivesTheFirstTypeThatFits()
    {
        var checkedCases = 0;
        Gen.Select(Gen.UInt[0, MostProperties].Array[0, MostTypes], Gen.UInt, Gen.UInt[0, MostProperties]).Sample(
            (flags, allowed, wanted) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var table = new byte[TableBytes];
                BinaryPrimitives.WriteUInt32LittleEndian(table, (uint)flags.Length);
                for (var i = 0; i < flags.Length; i++)
                {
                    BinaryPrimitives.WriteUInt32LittleEndian(table.AsSpan(VkEnums.MemoryTypesOffset + (i * TypeBytes)), flags[i]);
                }

                var first = -1;
                for (var i = flags.Length - 1; i >= 0; i--)
                {
                    first = (allowed & (1U << i)) != 0 && (flags[i] & wanted) == wanted ? i : first;
                }

                return FindOrNone(table, allowed, wanted) == first;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that each shader is whole SPIR-V words and each pipeline state writes only inside its buffer.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyPipelineState_StaysInsideItsBuffer()
    {
        const int Room = 128;
        const int Guard = 8;
        const byte Untouched = 0xAB;
        var shaders = new[] { VulkanShaderCode.Vertex.ToArray(), VulkanShaderCode.TileFragment.ToArray(), VulkanShaderCode.SolidFragment.ToArray() };
        foreach (var shader in shaders)
        {
            await Assert.That(shader.Length % BytesPerPixel).IsEqualTo(0);
            await Assert.That(BinaryPrimitives.ReadUInt32LittleEndian(shader)).IsEqualTo(SpirvMagic);
        }

        var checkedCases = 0;
        Gen.Select(Gen.UInt, Gen.ULong).Sample(
            (stage, module) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var buffer = new byte[Room + Guard];
                buffer.AsSpan().Fill(Untouched);
                var target = buffer.AsSpan(0, Room);
                VulkanPipelineState.Stage(target, stage, module, 0);
                VulkanPipelineState.VertexInput(target);
                VulkanPipelineState.InputAssembly(target);
                VulkanPipelineState.Viewport(target);
                VulkanPipelineState.Rasterization(target);
                VulkanPipelineState.Multisample(target);
                VulkanPipelineState.ColorBlend(new byte[Room], target);
                VulkanPipelineState.Dynamic([stage, stage], target);
                return !buffer.AsSpan(Room).ContainsAnyExcept(Untouched);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Finds a memory type, or -1 when the call refuses.</summary>
    /// <param name="table">The memory table.</param>
    /// <param name="allowed">The allowed types.</param>
    /// <param name="wanted">The wanted properties.</param>
    /// <returns>The type, or -1.</returns>
    private static int FindOrNone(byte[] table, uint allowed, uint wanted)
    {
        try
        {
            return VulkanMemory.FindType(table, allowed, wanted);
        }
        catch (InvalidOperationException)
        {
            return -1;
        }
    }

    /// <summary>Copies pixels to one image, then to a second, then back, in two submissions joined by a semaphore.</summary>
    /// <param name="context">The context.</param>
    /// <param name="commands">The commands.</param>
    /// <param name="size">The size.</param>
    /// <param name="pixels">The pixels.</param>
    /// <param name="blit">Whether the second copy is a blit.</param>
    /// <param name="semaphore">The semaphore joining the submissions.</param>
    /// <returns>Whether the pixels came back.</returns>
    private static bool RoundTrips(VulkanContext context, VulkanFrameCommands commands, BlitSize size, ReadOnlySpan<byte> pixels, bool blit, ulong semaphore)
    {
        const uint Usage = VkEnums.ImageUsageTransferSource | VkEnums.ImageUsageTransferDestination | VkEnums.ImageUsageSampled;
        using var up = new VulkanBuffer(context, pixels.Length, VkEnums.BufferUsageTransferSource);
        using var down = new VulkanBuffer(context, pixels.Length, VkEnums.BufferUsageTransferDestination);
        using var first = new VulkanImage(context, size.SourceWidth, size.SourceHeight, Usage);
        using var second = new VulkanImage(context, size.TargetWidth, size.TargetHeight, Usage);
        pixels.CopyTo(up.Memory);
        down.Memory.Clear();
        if (!commands.Begin())
        {
            return false;
        }

        VulkanCommands.Barrier(commands.Buffer, first.Handle, ToDestination);
        VulkanCommands.CopyBufferToImage(commands.Buffer, up.Handle, 0, first.Handle, size.SourceWidth, size.SourceHeight);
        VulkanCommands.Barrier(commands.Buffer, first.Handle, ToSource);
        if (!commands.SubmitAndWait(new(0, semaphore)) || !commands.Begin())
        {
            return false;
        }

        VulkanCommands.Barrier(commands.Buffer, second.Handle, ToDestination);
        CopyAcross(commands, first, second, size, blit);
        VulkanCommands.Barrier(commands.Buffer, second.Handle, ToSource);
        VulkanCommands.CopyImageToBuffer(commands.Buffer, second.Handle, down.Handle, size.TargetWidth, size.TargetHeight);
        return commands.SubmitAndWait(new(semaphore, 0)) && down.Memory[..pixels.Length].SequenceEqual(pixels) && up.Size == pixels.Length
            && first.Width == size.SourceWidth && first.Height == size.SourceHeight;
    }

    /// <summary>Records a copy or a same-size blit.</summary>
    /// <param name="commands">The commands.</param>
    /// <param name="first">The source.</param>
    /// <param name="second">The destination.</param>
    /// <param name="size">The sizes.</param>
    /// <param name="blit">Whether to blit.</param>
    private static void CopyAcross(VulkanFrameCommands commands, VulkanImage first, VulkanImage second, BlitSize size, bool blit)
    {
        if (blit)
        {
            VulkanCommands.Blit(commands.Buffer, first.Handle, second.Handle, size);
            return;
        }

        VulkanCommands.CopyImage(commands.Buffer, first.Handle, second.Handle, size.SourceWidth, size.SourceHeight);
    }
}
