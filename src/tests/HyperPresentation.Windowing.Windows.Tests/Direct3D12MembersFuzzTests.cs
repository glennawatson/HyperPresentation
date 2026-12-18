// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Concurrent;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using CsCheck;
using HyperPresentation.Core.Layout;
using HyperPresentation.Core.Rendering;
using HyperPresentation.Rendering.Direct3D12;
using HyperPresentation.Rendering.Direct3D12.Interop;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Rendering;
using Direct3DComObjects = HyperPresentation.Rendering.Direct3D.Interop.Direct3DComObjects;
using Direct3DInterface = HyperPresentation.Rendering.Direct3D.Interop.Direct3DInterface<HyperPresentation.Rendering.Direct3D12.Interop.ID3D12Resource>;
using Direct3DObjectHandle = HyperPresentation.Rendering.Direct3D.Interop.Direct3DObjectHandle;
using HResult = HyperPresentation.Rendering.Direct3D12.Interop.HResult;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Calls the Direct3D 12 types directly with generated sizes and colours and reads back what they draw. Skips off Windows.</summary>
[SupportedOSPlatform("windows")]
public sealed class Direct3D12MembersFuzzTests
{
    /// <summary>The largest side of a frame or tile.</summary>
    private const int MostSide = 16;

    /// <summary>The largest alignment, as a power of two.</summary>
    private const int MostAlignmentShift = 12;

    /// <summary>The alpha of an opaque colour.</summary>
    private const uint Opaque = 0xFF000000;

    /// <summary>The state of a texture that is copied to.</summary>
    private const uint CopyDestination = 0x400;

    /// <summary>The state of a texture a pixel shader reads.</summary>
    private const uint PixelResource = 0x80;

    /// <summary>The heap of memory only the GPU uses.</summary>
    private const uint DefaultHeap = 1;

    /// <summary>The view slots a frame here needs: the white texture and one more.</summary>
    private const int ViewSlots = 2;

    /// <summary>The alignment of a row in an upload buffer.</summary>
    private const int RowAlignment = 256;

    /// <summary>The bytes of one pixel.</summary>
    private const int PixelBytes = 4;

    /// <summary>Verifies that a frame drawn through the concrete frame pass, clip and tile included, reads back as its colour.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyColourAndSize_IsReadBackThroughTheConcretePass()
    {
        using var backend = new Direct3D12RenderBackend();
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

    /// <summary>Verifies that any size is aligned upwards to the next multiple, and no further.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnySize_IsAlignedUp()
    {
        var checkedCases = 0;
        Gen.Select(Gen.Int[0, int.MaxValue >> MostAlignmentShift], Gen.Int[0, MostAlignmentShift]).Sample(
            (value, shift) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var alignment = 1 << shift;
                var aligned = Direct3D12Device.AlignUp(value, alignment);
                return aligned % alignment == 0 && aligned >= value && aligned - value < alignment;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that a device frame of any size can be recorded with every layer call, shown and read back.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnySize_IsRecordedByTheDevice()
    {
        using var device = new Direct3D12Device(0);
        using var pipeline = Direct3D12Pipeline.Create(device);
        var checkedCases = 0;
        Gen.Select(Gen.Int[1, MostSide], Gen.Int[1, MostSide], Gen.Int[0, MostSide], Gen.Bool).Sample(
            (width, height, vertices, smooth) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                return RecordsFrame(device, pipeline, new(width, height), vertices, smooth);
            },
            iter: FuzzCounts.CostlyIterations,
            threads: 1);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Verifies that a tile keeps the pixels written into it, is dirty once, and waits for its upload until the backend has it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyTile_KeepsWhatIsWritten()
    {
        var checkedCases = 0;
        Gen.Select(Gen.Int[1, MostSide], Gen.Int[1, MostSide], Gen.Byte).Sample(
            (width, height, value) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var retired = new ConcurrentQueue<Direct3D12Retired>();
                var tile = (Direct3D12TileSurface)new Direct3D12SurfaceFactory(retired).Create(width, height);
                using var texture = new Direct3DObjectHandle(0, ownsHandle: false);
                var kept = new Direct3D12Retired(texture);
                return ReferenceEquals(kept.Texture, texture) && HoldsPixels(tile, width, height, value);
            },
            iter: FuzzCounts.Iterations,
            threads: 1);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that a success passes the check and a failure names its action.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyResult_PassesOrNamesItsAction()
    {
        var checkedCases = 0;
        Gen.Select(Gen.Int, Gen.String[Gen.Char['a', 'z'], 0, MostSide]).Sample(
            (result, action) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                try
                {
                    HResult.Check(result, action);
                    return result >= 0;
                }
                catch (InvalidOperationException refused)
                {
                    return result < 0 && refused.Message.Contains(action, StringComparison.Ordinal);
                }
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that a failure with the driver's own words carries the action and the words.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyDetail_IsCarriedByTheFailure()
    {
        var checkedCases = 0;
        var words = Gen.String[Gen.Char['a', 'z'], 0, MostSide];
        Gen.Select(Gen.Int[int.MinValue, -1], words, words).Sample(
            (result, action, detail) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                try
                {
                    HResult.Check(result, action, detail);
                    return false;
                }
                catch (InvalidOperationException refused)
                {
                    return refused.Message.Contains(action, StringComparison.Ordinal) && refused.Message.EndsWith(detail.Length == 0 ? "." : detail, StringComparison.Ordinal);
                }
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that any pixels are laid out row by row in the upload buffer when they are copied to a texture.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyPixels_AreLaidOutForTheCopy()
    {
        using var device = new Direct3D12Device(0);
        device.Resize(MostSide, MostSide);
        var checkedCases = 0;
        Gen.Select(Gen.Int[1, MostSide], Gen.Int[1, MostSide], Gen.Byte, Gen.Bool).Sample(
            (width, height, seed, isNew) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                return CopiesRows(device, new(width, height), seed, isNew);
            },
            iter: FuzzCounts.CostlyIterations,
            threads: 1);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Verifies that wrapping and taking a resource keeps the caller's count of references right.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyResource_IsWrappedAndTakenWithoutLosingReferences()
    {
        using var device = new Direct3D12Device(0);
        var checkedCases = 0;
        Gen.Select(Gen.Int[1, MostSide], Gen.Int[1, MostSide]).Sample(
            (width, height) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var texture = device.CreateTexture(width, height, 0, PixelResource);
                using var owner = new Direct3DInterface(texture);
                var pointer = owner.ToPointer();
                var before = References(pointer);
                Direct3DComObjects.Wrap(pointer, out ID3D12Resource wrapped);
                Direct3DComObjects.Release(wrapped);
                _ = Marshal.AddRef(pointer);
                Direct3DComObjects.Take(pointer, out ID3D12Resource taken);
                Direct3DComObjects.Release(taken);
                return References(pointer) == before && ReferenceEquals(owner.Handle, texture) && texture.ToPointer() == pointer;
            },
            iter: FuzzCounts.CostlyIterations,
            threads: 1);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Counts the references held on an object.</summary>
    /// <param name="pointer">The object.</param>
    /// <returns>The count.</returns>
    private static int References(nint pointer)
    {
        _ = Marshal.AddRef(pointer);
        return Marshal.Release(pointer);
    }

    /// <summary>Draws one colour over the frame through a pass made directly, and reads it back.</summary>
    /// <param name="backend">The backend.</param>
    /// <param name="color">The opaque colour.</param>
    /// <param name="smooth">Whether the tile is drawn smoothed.</param>
    /// <returns>Whether the frame's first pixel is the colour and the backend reports its parts.</returns>
    private static bool DrawsAndReads(Direct3D12RenderBackend backend, uint color, bool smooth)
    {
        var size = backend.Size;
        using var tile = backend.Surfaces.Create(1, 1);
        _ = tile.Write(color, static (target, in value) =>
        {
            MemoryMarshal.Cast<byte, uint>(target.Pixels).Fill(value);
            return true;
        });
        using (backend.BeginFrame())
        {
            var pass = new QuadFramePass<Direct3D12TileSurface>(backend);
            var all = new LayoutRect(0, 0, size.Width, size.Height);
            pass.Clear(Opaque);
            pass.SetClip(all);
            pass.FillRect(all, color);
            pass.DrawSurface(tile, all, smooth);
            pass.ClearClip();
            pass.SetOpacity(1);
            pass.Dispose();
        }

        backend.Present();
        var pixels = new byte[size.Width * size.Height * PixelBytes];
        backend.ReadPixels(pixels);
        return MemoryMarshal.Read<uint>(pixels) == color && !backend.Quads.Batches.IsEmpty && backend.Device.Width == size.Width;
    }

    /// <summary>Records one frame through the device and the pipeline, with its layer and a texture upload.</summary>
    /// <param name="device">The device.</param>
    /// <param name="pipeline">The pipeline.</param>
    /// <param name="size">The frame size.</param>
    /// <param name="vertices">The vertices of the frame.</param>
    /// <param name="smooth">Whether the sampler blends.</param>
    /// <returns>Whether the device reports the frame.</returns>
    private static bool RecordsFrame(Direct3D12Device device, Direct3D12Pipeline pipeline, SurfaceSize size, int vertices, bool smooth)
    {
        device.Resize(size.Width, size.Height);
        device.EnsureLayer();
        pipeline.Reserve(vertices, ViewSlots);
        using var buffer = device.CreateBuffer(DefaultHeap, (ulong)size.Width * PixelBytes, CopyDestination);
        using var upload = device.CreateUploadBuffer((ulong)size.Width * PixelBytes);
        using var texture = device.CreateTexture(size.Width, size.Height, 0, PixelResource);
        pipeline.WriteView(1, texture);
        device.BeginFrame();
        device.Transition(texture, PixelResource, CopyDestination);
        device.Transition(texture, CopyDestination, PixelResource);
        device.OpenLayer();
        device.CloseLayer();
        pipeline.BeginFrame(new QuadVertex[vertices]);
        pipeline.BindView(1);
        pipeline.BindSampler(smooth);
        device.EndFrame();
        var pixels = new byte[size.Width * size.Height * PixelBytes];
        device.ReadPixels(pixels);
        return FieldValues.All(
            device.HasTarget,
            device.Width == size.Width,
            device.Height == size.Height,
            !device.Layer.IsInvalid,
            !buffer.IsInvalid,
            !upload.IsInvalid);
    }

    /// <summary>Writes a tile and reads it back through a lease.</summary>
    /// <param name="tile">The tile.</param>
    /// <param name="width">The width it was made with.</param>
    /// <param name="height">The height it was made with.</param>
    /// <param name="value">The byte written.</param>
    /// <returns>Whether every answer matched.</returns>
    private static bool HoldsPixels(Direct3D12TileSurface tile, int width, int height, byte value)
    {
        var shaped = FieldValues.All(tile.Width == width, tile.Height == height, tile.ByteSize == width * height * PixelBytes, tile.Stride >= width * PixelBytes);
        _ = tile.Write(value, static (target, in written) =>
        {
            target.Pixels.Fill(written);
            return true;
        });
        var pending = FieldValues.All(!tile.UploadPending, tile.TakeDirty(), !tile.TakeDirty());
        var leased = tile.TryLease(out var pixels) && pixels[0] == value;
        tile.EndLease();
        tile.Dispose();
        return FieldValues.All(shaped, pending, leased, tile.IsDisposed, !tile.TryLease(out _));
    }

    /// <summary>Records one copy of pixels into a texture and compares the upload buffer's rows with them.</summary>
    /// <param name="device">The device.</param>
    /// <param name="size">The texture size.</param>
    /// <param name="seed">The pixel pattern.</param>
    /// <param name="isNew">Whether the texture has never been read by a shader.</param>
    /// <returns>Whether each row is where it belongs.</returns>
    private static bool CopiesRows(Direct3D12Device device, SurfaceSize size, byte seed, bool isNew)
    {
        var stride = size.Width * PixelBytes;
        var pixels = new byte[stride * size.Height];
        for (var i = 0; i < pixels.Length; i++)
        {
            pixels[i] = unchecked((byte)(seed + i));
        }

        using var upload = new Direct3D12UploadBuffer(device);
        upload.Ensure(Direct3D12Textures.UploadSize(size.Width, size.Height));
        using var texture = device.CreateTexture(size.Width, size.Height, 0, isNew ? CopyDestination : PixelResource);
        device.BeginFrame();
        Direct3D12Textures.Copy(device, upload, 0, new(texture, size.Width, size.Height, stride, isNew), pixels);
        device.EndFrame();
        var pitch = Direct3D12Device.AlignUp(stride, RowAlignment);
        for (var row = 0; row < size.Height; row++)
        {
            if (!upload.Mapped.Slice(row * pitch, stride).SequenceEqual(pixels.AsSpan(row * stride, stride)))
            {
                return false;
            }
        }

        return true;
    }
}
