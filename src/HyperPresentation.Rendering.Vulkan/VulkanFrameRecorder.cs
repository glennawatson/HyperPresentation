// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using HyperPresentation.Rendering.Vulkan.Interop;

namespace HyperPresentation.Rendering.Vulkan;

/// <summary>Turns the operations of a frame into GPU work: uploads the tiles that changed, then draws everything, with a pass of its own for a layer that fades.</summary>
public static unsafe class VulkanFrameRecorder
{
    /// <summary>The bytes per pixel.</summary>
    private const int BytesPerPixel = 4;

    /// <summary>The pipeline stage and access of a finished upload, which the fragment shader waits for.</summary>
    private static readonly ImageTransition UploadDone = new(
        VkEnums.LayoutTransferDestination,
        VkEnums.LayoutShaderReadOnly,
        VkEnums.AccessTransferWrite,
        VkEnums.AccessShaderRead,
        VkEnums.StageTransfer,
        VkEnums.StageFragmentShader);

    /// <summary>The transition of an image that was never written.</summary>
    private static readonly ImageTransition BeforeFirstUpload = new(
        VkEnums.LayoutUndefined,
        VkEnums.LayoutTransferDestination,
        0,
        VkEnums.AccessTransferWrite,
        VkEnums.StageTopOfPipe,
        VkEnums.StageTransfer);

    /// <summary>The transition of an image a shader has read, before it is written again.</summary>
    private static readonly ImageTransition BeforeReupload = new(
        VkEnums.LayoutShaderReadOnly,
        VkEnums.LayoutTransferDestination,
        VkEnums.AccessShaderRead,
        VkEnums.AccessTransferWrite,
        VkEnums.StageFragmentShader,
        VkEnums.StageTransfer);

    /// <summary>The transition that readies the layer to be drawn into afresh, after any earlier layer of the frame was sampled.</summary>
    private static readonly ImageTransition BeforeLayer = new(
        VkEnums.LayoutUndefined,
        VkEnums.LayoutColorAttachment,
        0,
        VkEnums.AccessColorAttachmentRead | VkEnums.AccessColorAttachmentWrite,
        VkEnums.StageFragmentShader,
        VkEnums.StageColorAttachmentOutput);

    /// <summary>The transition of a drawn layer, which the fragment shader waits for.</summary>
    private static readonly ImageTransition LayerDone = new(
        VkEnums.LayoutColorAttachment,
        VkEnums.LayoutShaderReadOnly,
        VkEnums.AccessColorAttachmentWrite,
        VkEnums.AccessShaderRead,
        VkEnums.StageColorAttachmentOutput,
        VkEnums.StageFragmentShader);

    /// <summary>The barrier that lets the pass taken up again load what the frame's first pass drew.</summary>
    private static readonly ImageTransition FrameResumed = new(
        VkEnums.LayoutColorAttachment,
        VkEnums.LayoutColorAttachment,
        VkEnums.AccessColorAttachmentWrite,
        VkEnums.AccessColorAttachmentRead | VkEnums.AccessColorAttachmentWrite,
        VkEnums.StageColorAttachmentOutput,
        VkEnums.StageColorAttachmentOutput);

    /// <summary>Records and runs one frame.</summary>
    /// <param name="frame">The objects the frame uses.</param>
    /// <param name="ops">The operations in drawing order.</param>
    /// <param name="previous">The operations the frame target was last drawn from, or <see langword="null"/> when the target does not hold a drawn frame.</param>
    /// <param name="uploads">A list the caller keeps between frames. It is cleared here and holds the tiles uploaded this frame.</param>
    /// <param name="window">The window the finished frame is shown in, or <see langword="null"/> when the frame is only read back.</param>
    /// <returns><see langword="true"/> when the target already held this frame, so the scene was not drawn again.</returns>
    /// <exception cref="InvalidOperationException">The GPU failed.</exception>
    public static bool Render(VulkanFrameResources frame, List<VulkanDrawOp> ops, List<VulkanDrawOp>? previous, List<VulkanTileSurface> uploads, IVulkanFrameOutput? window)
    {
        var total = PrepareTiles(frame, ops, uploads);

        // The target still holds the frame when the same operations are asked for and no tile has new pixels, so only showing it is left.
        var kept = previous is not null && uploads.Count == 0 && CollectionsMarshal.AsSpan(ops).SequenceEqual(CollectionsMarshal.AsSpan(previous));
        if (kept && window is null)
        {
            return true;
        }

        frame.EnsureStaging(total);
        var offset = 0;
        foreach (var tile in uploads)
        {
            ArgumentNullException.ThrowIfNull(frame.Staging);
            tile.Pixels.CopyTo(frame.Staging.Memory[offset..]);
            offset += tile.Width * tile.Height * BytesPerPixel;
        }

        frame.Commands.Begin();
        if (!kept)
        {
            RecordUploads(frame, uploads);
            VulkanCommands.BeginFrame(frame.Commands.Buffer, frame.Pipelines.RenderPass, frame.Target.Framebuffer, frame.Target.Width, frame.Target.Height);
            RecordDraws(frame, ops);
            NativeMethods.CmdEndRenderPass(frame.Commands.Buffer);
        }

        window?.RecordCopy(frame.Commands.Buffer, frame.Target);
        frame.Commands.SubmitAndWait();
        window?.Present();
        return kept;
    }

    /// <summary>Makes sure every tile in the frame has a GPU image and finds the ones whose pixels must be uploaded.</summary>
    /// <param name="frame">The objects the frame uses.</param>
    /// <param name="ops">The operations.</param>
    /// <param name="uploads">Receives the tiles to upload, each once, in the order they are staged.</param>
    /// <returns>The bytes the uploads need.</returns>
    private static int PrepareTiles(VulkanFrameResources frame, List<VulkanDrawOp> ops, List<VulkanTileSurface> uploads)
    {
        uploads.Clear();
        var total = 0;
        foreach (var op in ops)
        {
            if (op.Tile is { } tile)
            {
                total += StageIfChanged(frame, tile, uploads);
            }
        }

        return total;
    }

    /// <summary>Creates a tile's GPU image on first use and adds the tile to the uploads when its pixels are new or changed.</summary>
    /// <param name="frame">The objects the frame uses.</param>
    /// <param name="tile">The tile.</param>
    /// <param name="uploads">The tiles to upload so far.</param>
    /// <returns>The bytes the tile adds to the staging buffer, or zero when it needs no upload.</returns>
    private static int StageIfChanged(VulkanFrameResources frame, VulkanTileSurface tile, List<VulkanTileSurface> uploads)
    {
        var created = tile.Image is null;
        if (created)
        {
            CreateTileResources(frame, tile);
        }

        // Taking the dirty flag clears it, so a tile drawn twice in one frame is staged only the first time.
        var changed = tile.TakeDirty() || created;
        if (!changed)
        {
            return 0;
        }

        uploads.Add(tile);
        return tile.Width * tile.Height * BytesPerPixel;
    }

    /// <summary>Creates the GPU image of a tile and the two descriptor sets that sample it.</summary>
    /// <param name="frame">The objects the frame uses.</param>
    /// <param name="tile">The tile.</param>
    private static void CreateTileResources(VulkanFrameResources frame, VulkanTileSurface tile)
    {
        var image = new VulkanImage(frame.Context, tile.Width, tile.Height, VkEnums.ImageUsageSampled | VkEnums.ImageUsageTransferDestination);
        tile.Image = image;
        tile.NearestSet = VulkanDescriptors.Allocate(frame.Context, frame.Pipelines);
        tile.LinearSet = VulkanDescriptors.Allocate(frame.Context, frame.Pipelines);
        VulkanDescriptors.Write(frame.Context, tile.NearestSet, frame.Pipelines.NearestSampler, image.View);
        VulkanDescriptors.Write(frame.Context, tile.LinearSet, frame.Pipelines.LinearSampler, image.View);
        tile.IsFirstUpload = true;
    }

    /// <summary>Records the copy of each changed tile from the staging buffer into its image.</summary>
    /// <param name="frame">The objects the frame uses.</param>
    /// <param name="uploads">The tiles to upload.</param>
    private static void RecordUploads(VulkanFrameResources frame, List<VulkanTileSurface> uploads)
    {
        ulong offset = 0;
        foreach (var tile in uploads)
        {
            var image = tile.Image;
            ArgumentNullException.ThrowIfNull(image);
            ArgumentNullException.ThrowIfNull(frame.Staging);
            var before = tile.IsFirstUpload ? BeforeFirstUpload : BeforeReupload;
            VulkanCommands.Barrier(frame.Commands.Buffer, image.Handle, before);
            VulkanCommands.CopyBufferToImage(frame.Commands.Buffer, frame.Staging.Handle, offset, image.Handle, tile.Width, tile.Height);
            VulkanCommands.Barrier(frame.Commands.Buffer, image.Handle, UploadDone);
            tile.IsFirstUpload = false;
            offset += (ulong)(tile.Width * tile.Height * BytesPerPixel);
        }
    }

    /// <summary>Records a clip, which narrows the dynamic scissor, or an unclip, which widens it to the whole frame again.</summary>
    /// <param name="frame">The objects the frame uses.</param>
    /// <param name="op">The clip or unclip.</param>
    private static void RecordClip(VulkanFrameResources frame, in VulkanDrawOp op)
    {
        if (op.Kind == VulkanDrawKind.Clip)
        {
            VulkanCommands.SetScissor(frame.Commands.Buffer, (int)op.X, (int)op.Y, (int)op.Width, (int)op.Height);
            return;
        }

        VulkanCommands.SetScissor(frame.Commands.Buffer, 0, 0, frame.Target.Width, frame.Target.Height);
    }

    /// <summary>Records every operation inside the render pass, which is left for a pass of its own while a layer is drawn.</summary>
    /// <param name="frame">The objects the frame uses.</param>
    /// <param name="ops">The operations.</param>
    private static void RecordDraws(VulkanFrameResources frame, List<VulkanDrawOp> ops)
    {
        var buffer = frame.Commands.Buffer;

        // The clip in force, which a new pass has to be given again.
        var clip = new VulkanDrawOp(VulkanDrawKind.Unclip, null, 0, 0, 0, 0, default, false);
        ulong bound = 0;
        foreach (var op in ops)
        {
            if (op.Kind == VulkanDrawKind.Clear)
            {
                VulkanCommands.ClearFrame(buffer, frame.Target.Width, frame.Target.Height, op.Color);
                continue;
            }

            if (op.Kind is VulkanDrawKind.Clip or VulkanDrawKind.Unclip)
            {
                clip = op;
                RecordClip(frame, clip);
                continue;
            }

            if (op.Kind == VulkanDrawKind.BeginLayer)
            {
                OpenLayer(frame, clip);
                continue;
            }

            if (op.Kind == VulkanDrawKind.EndLayer)
            {
                bound = CompositeLayer(frame, op.Color, bound);
                RecordClip(frame, clip);
                continue;
            }

            bound = DrawOp(frame, op, bound);
        }
    }

    /// <summary>Records one fill or tile draw.</summary>
    /// <param name="frame">The objects the frame uses.</param>
    /// <param name="op">The draw.</param>
    /// <param name="bound">The pipeline bound so far.</param>
    /// <returns>The pipeline bound after the draw.</returns>
    private static ulong DrawOp(VulkanFrameResources frame, in VulkanDrawOp op, ulong bound)
    {
        var pipeline = op.Kind == VulkanDrawKind.Tile ? frame.Pipelines.TilePipeline : frame.Pipelines.SolidPipeline;
        var now = BindPipeline(frame, pipeline, bound);
        if (op.Tile is { } tile)
        {
            BindSet(frame, op.Smooth ? tile.LinearSet : tile.NearestSet);
        }

        var push = new QuadPush(op.X, op.Y, op.Width, op.Height, frame.Target.Width, frame.Target.Height, op.Color);
        VulkanCommands.DrawQuad(frame.Commands.Buffer, frame.Pipelines.PipelineLayout, push);
        return now;
    }

    /// <summary>Leaves the frame's pass and starts one that draws into the layer, which begins transparent.</summary>
    /// <param name="frame">The objects the frame uses.</param>
    /// <param name="clip">The clip or unclip in force.</param>
    private static void OpenLayer(VulkanFrameResources frame, in VulkanDrawOp clip)
    {
        var buffer = frame.Commands.Buffer;
        var layer = frame.EnsureLayer().Target;
        NativeMethods.CmdEndRenderPass(buffer);
        VulkanCommands.Barrier(buffer, layer.Image.Handle, BeforeLayer);
        VulkanCommands.BeginFrame(buffer, frame.Pipelines.RenderPass, layer.Framebuffer, layer.Width, layer.Height);
        VulkanCommands.ClearFrame(buffer, layer.Width, layer.Height, default);
        RecordClip(frame, clip);
    }

    /// <summary>Leaves the layer's pass, takes up the frame's again and draws the layer over the whole of it.</summary>
    /// <param name="frame">The objects the frame uses.</param>
    /// <param name="tint">White at the layer's alpha, premultiplied.</param>
    /// <param name="bound">The pipeline bound so far.</param>
    /// <returns>The pipeline bound after the draw.</returns>
    private static ulong CompositeLayer(VulkanFrameResources frame, in VulkanColor tint, ulong bound)
    {
        var buffer = frame.Commands.Buffer;
        var layer = frame.EnsureLayer();
        var target = frame.Target;
        NativeMethods.CmdEndRenderPass(buffer);
        VulkanCommands.Barrier(buffer, layer.Target.Image.Handle, LayerDone);
        VulkanCommands.Barrier(buffer, target.Image.Handle, FrameResumed);
        VulkanCommands.BeginFrame(buffer, frame.Pipelines.RenderPass, target.Framebuffer, target.Width, target.Height);
        var now = BindPipeline(frame, frame.Pipelines.TilePipeline, bound);
        BindSet(frame, layer.Set);
        VulkanCommands.DrawQuad(buffer, frame.Pipelines.PipelineLayout, new(0, 0, target.Width, target.Height, target.Width, target.Height, tint));
        return now;
    }

    /// <summary>Binds a pipeline, unless it is bound already.</summary>
    /// <param name="frame">The objects the frame uses.</param>
    /// <param name="pipeline">The pipeline.</param>
    /// <param name="bound">The pipeline bound so far.</param>
    /// <returns>The pipeline now bound.</returns>
    private static ulong BindPipeline(VulkanFrameResources frame, ulong pipeline, ulong bound)
    {
        if (pipeline != bound)
        {
            NativeMethods.CmdBindPipeline(frame.Commands.Buffer, VkEnums.BindPointGraphics, pipeline);
        }

        return pipeline;
    }

    /// <summary>Binds the descriptor set of the image the next draw samples.</summary>
    /// <param name="frame">The objects the frame uses.</param>
    /// <param name="set">The set.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void BindSet(VulkanFrameResources frame, ulong set) =>
        NativeMethods.CmdBindDescriptorSets(frame.Commands.Buffer, VkEnums.BindPointGraphics, frame.Pipelines.PipelineLayout, 0, 1, &set, 0, null);
}
