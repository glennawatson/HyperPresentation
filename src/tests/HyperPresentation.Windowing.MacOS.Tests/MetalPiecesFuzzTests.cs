// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Concurrent;
using System.Text;
using CsCheck;
using HyperPresentation.Core.Rendering;
using HyperPresentation.Rendering.Metal;
using HyperPresentation.Rendering.Metal.Interop;
using HyperPresentation.Rendering.Metal.ObjectiveC;
using HyperPresentation.Testing;

namespace HyperPresentation.Windowing.Tests;

/// <summary>
/// Drives the parts of the Metal backend that are plain C#: tiles and their textures, the hand-off between threads, the numbers
/// given to Metal and the shader source. The device, backend and frame pass need a Mac's Metal and are not reached here.
/// </summary>
public sealed class MetalPiecesFuzzTests
{
    /// <summary>The largest side of a tile.</summary>
    private const int MostSide = 16;

    /// <summary>The bytes of a pixel.</summary>
    private const int BytesPerPixel = 4;

    /// <summary>The most textures attached to one tile.</summary>
    private const int MostTextures = 6;

    /// <summary>Metal's BGRA 8 bit pixel format.</summary>
    private const int Bgra8Unorm = 80;

    /// <summary>Metal's blend factor for one less the source's alpha.</summary>
    private const int OneMinusSourceAlpha = 5;

    /// <summary>Metal's triangle primitive.</summary>
    private const int Triangle = 3;

    /// <summary>Metal's command buffer status for a failure.</summary>
    private const int ErrorStatus = 5;

    /// <summary>Metal's render target usage.</summary>
    private const int RenderTargetUsage = 4;

    /// <summary>Verifies that a tile, an <see cref="ITextureOwner{TTexture}"/>, releases every texture it is given exactly once.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyTextures_AreReleasedOnceEach()
    {
        var checkedCases = 0;
        Gen.Select(Gen.Int[1, MostSide], Gen.Int[1, MostSide], Gen.Int[0, MostTextures], Gen.Int[0, MostTextures]).Sample(
            (width, height, textures, disposeAt) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var holds = new CountingHolds();
                var retired = new ConcurrentQueue<ObjectiveCReference>();
                var tile = (MetalTileSurface)new MetalSurfaceFactory(retired).Create(width, height);
                var attached = 0;
                for (var i = 0; i < textures; i++)
                {
                    if (i == disposeAt)
                    {
                        tile.Dispose();
                    }

                    attached += tile.TryAttach(ObjectiveCReference.Adopt(holds, i + 1)!) ? 1 : 0;
                }

                tile.Dispose();
                ObjectiveCReference? slot = null;
                TextureHandoff.Retire(ref slot, tile);
                var none = tile.Texture is null && tile.IsDisposed && retired.Count == textures;
                while (retired.TryDequeue(out var texture))
                {
                    texture.Dispose();
                }

                return none && attached == Math.Min(textures, disposeAt) && holds.Released == textures;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that a tile is dirty once after each write, keeps its size and lends no pixels once disposed.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyWrite_DirtiesATileOnce()
    {
        var checkedCases = 0;
        Gen.Select(Gen.Int[1, MostSide], Gen.Int[1, MostSide], Gen.Bool, Gen.Long).Sample(
            (width, height, written, serial) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var tile = new MetalTileSurface(width, height, new());
                var first = tile.TakeDirty() && !tile.TakeDirty();
                var wrote = tile.Write(written, static (RenderTarget _, in bool result) => result);
                tile.LastUsedSerial = serial;
                var again = wrote == written && tile.TakeDirty() && tile.LastUsedSerial == serial;
                var leased = tile.TryLease(out var pixels) && pixels.Length == tile.Stride * height && tile.Pixels.Length == pixels.Length;
                tile.EndLease();
                var sized = tile.Width == width && tile.Height == height && tile.ByteSize >= (long)width * height * BytesPerPixel;
                tile.Dispose();
                return first && again && leased && sized && !tile.TryLease(out _);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that a made object is passed on and a missing one is named in the failure.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyMissingObject_IsNamed()
    {
        var checkedCases = 0;
        Gen.Select(Gen.String.AlphaNumeric, Gen.Bool).Sample(
            (what, made) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var value = made ? new object() : null;
                try
                {
                    return ReferenceEquals(MetalRequired.Made(value, what), value) && made;
                }
                catch (InvalidOperationException ex)
                {
                    return !made && ex.Message.Contains(what, StringComparison.Ordinal);
                }
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that the numbers given to Metal are Apple's and the shader source names both functions.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyMetalNumber_IsApples()
    {
        var checkedCases = 0;
        Gen.Int[0, 1].Sample(
            second =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var load = second == 0 ? MetalLoadAction.DontCare : MetalLoadAction.Load;
                var store = second == 0 ? MetalStoreAction.DontCare : MetalStoreAction.Store;
                var filter = second == 0 ? MetalSamplerFilter.Nearest : MetalSamplerFilter.Linear;
                var factor = second == 0 ? MetalBlendFactor.Zero : MetalBlendFactor.One;
                var storage = second == 0 ? MetalStorageMode.Shared : MetalStorageMode.Managed;
                var function = second == 0 ? MetalShaderSource.VertexFunction : MetalShaderSource.FragmentFunction;
                return (int)load == second && (int)store == second && (int)filter == second && (int)factor == second && (int)storage == second
                    && MetalShaderSource.Text.Contains($" {function}(", StringComparison.Ordinal)
                    && Encoding.UTF8.GetByteCount(MetalShaderSource.Text) == MetalShaderSource.Text.Length;
            },
            iter: FuzzCounts.Iterations);

        Gen.OneOf(
                Gen.Const(new Numbered((int)MetalPixelFormat.Bgra8Unorm, Bgra8Unorm)),
                Gen.Const(new Numbered((int)MetalBlendFactor.OneMinusSourceAlpha, OneMinusSourceAlpha)),
                Gen.Const(new Numbered((int)MetalPrimitiveType.Triangle, Triangle)),
                Gen.Const(new Numbered((int)MetalTextureUsage.RenderTarget, RenderTargetUsage)),
                Gen.Const(new Numbered((int)MetalCommandBufferStatus.Error, ErrorStatus)),
                Gen.Const(new Numbered((int)MetalResourceOptions.StorageModeShared, 0)))
            .Sample(static numbered => numbered.Used == numbered.Apples, iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Counts the references released.</summary>
    private sealed class CountingHolds : IObjectiveCHolds
    {
        /// <summary>Gets the number released.</summary>
        internal int Released { get; private set; }

        /// <inheritdoc/>
        public void Retain(nint handle)
        {
            // Only adopted references are made here.
        }

        /// <inheritdoc/>
        public void Release(nint handle) => Released++;
    }

    /// <summary>A number the backend uses beside Apple's.</summary>
    /// <param name="Used">The backend's.</param>
    /// <param name="Apples">Apple's.</param>
    private sealed record Numbered(int Used, int Apples);
}
