// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers.Binary;
using System.Collections.Concurrent;
using CsCheck;
using HyperPresentation.Core.Layout;
using HyperPresentation.Core.Rendering;
using HyperPresentation.Rendering.Vulkan;
using HyperPresentation.Rendering.Vulkan.Interop;
using HyperPresentation.Testing;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Calls the Vulkan types directly with generated sizes, colours and results, and reads back what they record.</summary>
public sealed class VulkanMembersFuzzTests
{
    /// <summary>The reason given when there is no driver.</summary>
    private const string NoDriver = "This machine has no Vulkan driver.";

    /// <summary>The largest side of an image or frame.</summary>
    private const int MostSide = 16;

    /// <summary>The bytes of one pixel.</summary>
    private const int PixelBytes = 4;

    /// <summary>The usage of an image that is copied from and to.</summary>
    private const uint CopyUsage = VkEnums.ImageUsageTransferSource | VkEnums.ImageUsageTransferDestination;

    /// <summary>The alpha of an opaque colour.</summary>
    private const uint Opaque = 0xFF000000;

    /// <summary>The colour channels of a colour.</summary>
    private const uint Channels = 0x00FFFFFF;

    /// <summary>The change that readies a new image to be copied into.</summary>
    private static readonly ImageTransition Fill = new(
        VkEnums.LayoutUndefined,
        VkEnums.LayoutTransferDestination,
        0,
        VkEnums.AccessTransferWrite,
        VkEnums.StageTopOfPipe,
        VkEnums.StageTransfer);

    /// <summary>The change that readies a filled image to be copied from.</summary>
    private static readonly ImageTransition Drain = new(
        VkEnums.LayoutTransferDestination,
        VkEnums.LayoutTransferSource,
        VkEnums.AccessTransferWrite,
        VkEnums.AccessTransferRead,
        VkEnums.StageTransfer,
        VkEnums.StageTransfer);

    /// <summary>Verifies that pixels survive an upload, a copy, a blit and a download recorded through the command helpers.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyPixels_SurviveCopiesRecordedByTheCommands()
    {
        using var probe = VulkanContext.TryCreate();
        Skip.When(probe is null, NoDriver);
        using var context = VulkanContext.TryCreate()!;
        var checkedCases = 0;
        Gen.Select(Gen.Int[1, MostSide], Gen.Int[1, MostSide], Gen.UInt).Sample(
            (width, height, seed) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                return CopiesKeepPixels(context, width, height, seed);
            },
            iter: FuzzCounts.CostlyIterations,
            threads: 1);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Verifies that a quad drawn through the pipelines and a descriptor set leaves the colour asked for in the frame.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyColour_IsDrawnByTheCommands()
    {
        using var probe = VulkanContext.TryCreate();
        Skip.When(probe is null, NoDriver);
        using var context = VulkanContext.TryCreate()!;
        using var resources = new VulkanFrameResources(context);
        var checkedCases = 0;
        Gen.Select(Gen.Int[1, MostSide], Gen.Int[1, MostSide], Gen.UInt).Sample(
            (width, height, color) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                resources.Resize(width, height);
                return DrawsColour(context, resources, color | Opaque);
            },
            iter: FuzzCounts.CostlyIterations,
            threads: 1);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Verifies that a frame drawn through the concrete frame pass reads back its colour, however it is presented.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyColourAndSize_IsReadBackThroughTheConcretePass()
    {
        using var probe = VulkanContext.TryCreate();
        Skip.When(probe is null, NoDriver);
        using var backend = new VulkanRenderBackend(VulkanContext.TryCreate()!);
        var checkedCases = 0;
        Gen.Select(Gen.Int[1, MostSide], Gen.Int[1, MostSide], Gen.UInt, Gen.Bool).Sample(
            (width, height, color, smooth) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                backend.Resize(new(width, height));
                return DrawsAndReads(backend, color | Opaque, smooth);
            },
            iter: FuzzCounts.CostlyIterations,
            threads: 1);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Verifies that a tile keeps its pixels, takes one GPU image and gives it up once.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyTile_KeepsItsPixelsAndImage()
    {
        using var probe = VulkanContext.TryCreate();
        Skip.When(probe is null, NoDriver);
        using var context = VulkanContext.TryCreate()!;
        var checkedCases = 0;
        Gen.Select(Gen.Int[1, MostSide], Gen.Int[1, MostSide], Gen.Byte, Gen.ULong, Gen.ULong).Sample(
            (width, height, value, nearest, linear) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var retired = new ConcurrentQueue<VulkanRetired>();
                var tile = new VulkanTileSurface(width, height, retired);
                using var image = new VulkanImage(context, width, height, CopyUsage);
                var kept = TileKeeps(tile, width, height, value) && tile.TryAttach(image, nearest, linear) && ReferenceEquals(tile.Image, image);
                var sets = tile.NearestSet == nearest && tile.LinearSet == linear;
                tile.IsFirstUpload = true;
                var first = tile.IsFirstUpload;
                tile.Dispose();
                var given = retired.TryDequeue(out var entry) && ReferenceEquals(entry.Image, image) && entry.NearestSet == nearest && entry.LinearSet == linear;
                return FieldValues.All(kept, sets, first, given, tile.IsDisposed, tile.Image is null, !tile.TryLease(out _));
            },
            iter: FuzzCounts.CostlyIterations,
            threads: 1);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Verifies that the context reports its device consistently.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyVersion_IsBoundedByTheContext()
    {
        using var probe = VulkanContext.TryCreate();
        Skip.When(probe is null, NoDriver);
        using var context = VulkanContext.TryCreate()!;
        var checkedCases = 0;
        Gen.Select(Gen.UInt, Gen.UInt).Sample(
            (instance, device) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var usable = VulkanContext.UsableVersion(instance, device);
                return FieldValues.All(
                    usable <= Math.Min(instance, device),
                    context.ApiVersion != 0,
                    context.DeviceName.Length > 0,
                    context.QueueFamily != VkEnums.QueueFamilyIgnored,
                    !context.MemoryProperties.IsEmpty,
                    context.Calls.Device == context.LogicalDevice,
                    context.HasForeignQueue || !context.CanExportDmabuf);
            },
            iter: FuzzCounts.Iterations,
            threads: 1);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that results make, drop or dispose a handle as their value says.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyResult_MakesOrRefusesAHandle()
    {
        var checkedCases = 0;
        Gen.Select(Gen.OneOf(Gen.Const(0), Gen.Int), Gen.ULong, Gen.Long).Sample(
            (result, handle, pointer) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var good = result == VkConstants.Success;
                using var instance = new VulkanInstanceHandle(0);
                using var owned = new VulkanDeviceHandle(0, instance);
                var refused = Refused(() => _ = VkResults.Made(result, handle, "make")) && Refused(() => _ = VkResults.Made(result, (nint)pointer, "make"));
                var checkedOwned = Refused(() => VkResults.CheckOrDispose(result, owned, "check"));
                return FieldValues.All(
                    VkResults.MadeOrNone(result, handle) == (good ? handle : 0),
                    VkResults.MadeOrNone(result, (nint)pointer) == (good ? (nint)pointer : 0),
                    refused != good,
                    checkedOwned != good);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Tells whether an action is refused with an error that means Vulkan failed.</summary>
    /// <param name="action">The action.</param>
    /// <returns>Whether it threw.</returns>
    private static bool Refused(Action action)
    {
        try
        {
            action();
            return false;
        }
        catch (InvalidOperationException)
        {
            return true;
        }
    }

    /// <summary>Writes a tile and reads it back through a lease.</summary>
    /// <param name="tile">The tile.</param>
    /// <param name="width">The width it was made with.</param>
    /// <param name="height">The height it was made with.</param>
    /// <param name="value">The byte written.</param>
    /// <returns>Whether every answer matched.</returns>
    private static bool TileKeeps(VulkanTileSurface tile, int width, int height, byte value)
    {
        _ = tile.Write(value, static (target, in written) =>
        {
            target.Pixels.Fill(written);
            return true;
        });
        var dirty = FieldValues.All(tile.TakeDirty(), !tile.TakeDirty());
        var leased = tile.TryLease(out var pixels) && pixels[0] == value;
        tile.EndLease();
        return FieldValues.All(tile.Width == width, tile.Height == height, tile.ByteSize == width * height * PixelBytes, dirty, leased);
    }

    /// <summary>Records an upload, a copy, a blit and a download, submits them and compares the bytes.</summary>
    /// <param name="context">The context.</param>
    /// <param name="width">The width.</param>
    /// <param name="height">The height.</param>
    /// <param name="seed">The pixel pattern.</param>
    /// <returns>Whether the bytes came back.</returns>
    private static bool CopiesKeepPixels(VulkanContext context, int width, int height, uint seed)
    {
        var bytes = width * height * PixelBytes;
        using var upload = new VulkanBuffer(context, bytes, VkEnums.BufferUsageTransferSource);
        using var download = new VulkanBuffer(context, bytes, VkEnums.BufferUsageTransferDestination);
        using var first = new VulkanImage(context, width, height, CopyUsage);
        using var second = new VulkanImage(context, width, height, CopyUsage);
        using var third = new VulkanImage(context, width, height, CopyUsage);
        using var commands = new VulkanFrameCommands(context);
        for (var i = 0; i < width * height; i++)
        {
            BinaryPrimitives.WriteUInt32LittleEndian(upload.Memory[(i * PixelBytes)..], unchecked(seed + (uint)i));
        }

        var began = commands.Begin();
        var buffer = commands.Buffer;
        VulkanCommands.Barrier(buffer, first.Handle, Fill);
        VulkanCommands.CopyBufferToImage(buffer, upload.Handle, 0, first.Handle, width, height);
        VulkanCommands.Barrier(buffer, first.Handle, Drain);
        VulkanCommands.Barrier(buffer, second.Handle, Fill);
        VulkanCommands.CopyImage(buffer, first.Handle, second.Handle, width, height);
        VulkanCommands.Barrier(buffer, second.Handle, Drain);
        VulkanCommands.Barrier(buffer, third.Handle, Fill);
        VulkanCommands.Blit(buffer, second.Handle, third.Handle, new(width, height, width, height));
        VulkanCommands.Barrier(buffer, third.Handle, Drain);
        VulkanCommands.CopyImageToBuffer(buffer, third.Handle, download.Handle, width, height);
        var finished = commands.SubmitAndWait();
        return began && finished && download.Memory[..bytes].SequenceEqual(upload.Memory[..bytes]);
    }

    /// <summary>Draws one quad of a colour over a frame through a descriptor set and reads the frame back.</summary>
    /// <param name="context">The context.</param>
    /// <param name="resources">The sized resources.</param>
    /// <param name="color">The opaque colour.</param>
    /// <returns>Whether the frame holds the colour.</returns>
    private static bool DrawsColour(VulkanContext context, VulkanFrameResources resources, uint color)
    {
        var target = resources.Target;
        var pipelines = resources.Pipelines;
        var bytes = target.Width * target.Height * PixelBytes;
        using var download = new VulkanBuffer(context, bytes, VkEnums.BufferUsageTransferDestination);
        using var texture = new VulkanImage(context, 1, 1, CopyUsage | VkEnums.ImageUsageSampled);
        var set = VulkanDescriptors.Allocate(context, pipelines);
        VulkanDescriptors.Write(context, set, pipelines.NearestSampler, texture.View);
        var commands = resources.Commands;
        var began = commands.Begin();
        var buffer = commands.Buffer;
        VulkanCommands.BeginFrame(buffer, pipelines.RenderPass, target.Framebuffer, target.Width, target.Height);
        VulkanCommands.SetScissor(buffer, 0, 0, target.Width, target.Height);
        VulkanCommands.ClearFrame(buffer, target.Width, target.Height, VulkanColor.FromArgb(Opaque));
        VulkanCommands.BindPipeline(buffer, pipelines.SolidPipeline);
        VulkanCommands.BindSet(buffer, pipelines.PipelineLayout, set);
        VulkanCommands.DrawQuad(buffer, pipelines.PipelineLayout, new(0, 0, target.Width, target.Height, target.Width, target.Height, VulkanColor.FromArgb(color)));
        VulkanCommands.EndRenderPass(buffer);
        VulkanCommands.Barrier(buffer, target.Image.Handle, ReadTransitions.ToRead);
        VulkanCommands.CopyImageToBuffer(buffer, target.Image.Handle, download.Handle, target.Width, target.Height);
        var finished = commands.SubmitAndWait();
        VulkanDescriptors.Free(context, pipelines, set);
        return began && finished && BinaryPrimitives.ReadUInt32LittleEndian(download.Memory) == color;
    }

    /// <summary>Draws one colour over the frame through a pass made directly, and reads it back.</summary>
    /// <param name="backend">The backend.</param>
    /// <param name="color">The opaque colour.</param>
    /// <param name="smooth">Whether the tile is drawn smoothed.</param>
    /// <returns>Whether the first pixel is the colour of the last fill.</returns>
    private static bool DrawsAndReads(VulkanRenderBackend backend, uint color, bool smooth)
    {
        var size = backend.Size;
        using var tile = backend.Surfaces.Create(1, 1);
        _ = tile.Write(color, static (target, in value) =>
        {
            BinaryPrimitives.WriteUInt32LittleEndian(target.Pixels, value);
            return true;
        });
        using (backend.BeginFrame())
        {
            var pass = new VulkanFramePass(backend);
            var all = new LayoutRect(0, 0, size.Width, size.Height);
            pass.Clear(Opaque);
            pass.SetClip(all);
            pass.FillRect(all, color);
            pass.DrawSurface(tile, all, smooth);

            // A solid fill after a tile is drawn with the tile's texture still bound.
            pass.FillRect(all, color ^ Channels);
            pass.ClearClip();
            pass.SetOpacity(1);
            backend.Record(new(VulkanDrawKind.Unclip, null, 0, 0, 0, 0, default, false));
        }

        backend.Present();
        var pixels = new byte[size.Width * size.Height * PixelBytes];
        backend.ReadPixels(pixels);
        return BinaryPrimitives.ReadUInt32LittleEndian(pixels) == (color ^ Channels);
    }
}
