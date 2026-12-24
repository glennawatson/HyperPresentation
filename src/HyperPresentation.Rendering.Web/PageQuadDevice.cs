// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.JavaScript;
using HyperPresentation.Core.Rendering;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Rendering.Web;

/// <summary>
/// The quad device that draws with a GPU context of a canvas: WebGPU or WebGL 2. It only passes each call to the page, so it has
/// nothing a test outside a browser can run: the tests that run in a browser cover it, and the backend's logic is tested with a
/// device of their own.
/// </summary>
[ExcludeFromCodeCoverage]
[DebuggerDisplay("PageQuadDevice {Kind}")]
public sealed class PageQuadDevice : IQuadDevice, ICoverageFiller
{
    /// <summary>The width that tells the page to stop clipping.</summary>
    private const int NoClip = -1;

    /// <summary>The device's state in the page.</summary>
    private readonly JSObject _state;

    /// <summary>Fills glyph outlines with the page's own canvas.</summary>
    private readonly PageCoverageFiller _filler = new();

    /// <summary>One once the device is disposed.</summary>
    private int _disposed;

    /// <summary>Initializes a new instance of the <see cref="PageQuadDevice"/> class.</summary>
    /// <param name="state">The device's state in the page.</param>
    /// <param name="kind">The GPU interface the state draws with.</param>
    private PageQuadDevice(JSObject state, RenderBackendKind kind)
    {
        _state = state;
        Kind = kind;
    }

    /// <inheritdoc/>
    public RenderBackendKind Kind { get; }

    /// <inheritdoc/>
    public bool IsLost => Volatile.Read(ref _disposed) != 0 || NativeMethods.IsLost(_state);

    /// <summary>
    /// Loads the page's half of the devices and asks the browser for its WebGPU device, which it gives only after a wait. Call it
    /// once, before the first device is made.
    /// </summary>
    /// <param name="cancellationToken">Cancels the load.</param>
    /// <returns>A task that completes when devices can be made.</returns>
    public static async Task LoadAsync(CancellationToken cancellationToken)
    {
        var assembly = typeof(PageQuadDevice).Assembly;
        await EmbeddedModules.ImportAsync(NativeMethods.Module, assembly, "HyperPresentation.Rendering.Web.QuadDevice.js", cancellationToken).ConfigureAwait(false);
        await EmbeddedModules.ImportAsync(NativeMethods.WebGl2Module, assembly, "HyperPresentation.Rendering.Web.WebGl2.js", cancellationToken).ConfigureAwait(false);
        await EmbeddedModules.ImportAsync(NativeMethods.WebGpuModule, assembly, "HyperPresentation.Rendering.Web.WebGpu.js", cancellationToken).ConfigureAwait(false);

        // A browser with no WebGPU answers false, and the WebGL 2 device is then the one that is made.
        _ = await NativeMethods.PrepareWebGpuAsync().WaitAsync(cancellationToken).ConfigureAwait(false);
    }

    /// <summary>Makes the device that draws a canvas with one GPU interface.</summary>
    /// <param name="canvas">The canvas element.</param>
    /// <param name="kind">The interface: <see cref="RenderBackendKind.WebGpu"/> or <see cref="RenderBackendKind.WebGl"/>.</param>
    /// <param name="keepsFrame">Whether the canvas keeps its frame after the browser shows it, so it can be read back later.</param>
    /// <returns>The device, or <see langword="null"/> when the browser gives the canvas no context of that kind.</returns>
    public static PageQuadDevice? TryCreate(JSObject canvas, RenderBackendKind kind, bool keepsFrame)
    {
        ArgumentNullException.ThrowIfNull(canvas);
        var state = kind == RenderBackendKind.WebGpu ? NativeMethods.CreateWebGpu(canvas, keepsFrame) : NativeMethods.CreateWebGl2(canvas, keepsFrame);
        return state is null ? null : new(state, kind == RenderBackendKind.WebGpu ? RenderBackendKind.WebGpu : RenderBackendKind.WebGl);
    }

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Resize(int width, int height) => NativeMethods.Resize(_state, width, height);

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int CreateTexture(int width, int height) => NativeMethods.CreateTexture(_state, width, height);

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void UploadTexture(int texture, SurfaceSize size, int stride, ReadOnlySpan<byte> pixels) =>
        NativeMethods.UploadTexture(_state, texture, size.Width, size.Height, stride, Readable(pixels));

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void DeleteTexture(int texture) => NativeMethods.DeleteTexture(_state, texture);

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void BeginFrame(ReadOnlySpan<QuadVertex> vertices) => NativeMethods.BeginFrame(_state, Readable(MemoryMarshal.AsBytes(vertices)));

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Clear(uint argb) => NativeMethods.Clear(_state, unchecked((int)argb));

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void BeginLayer() => NativeMethods.BeginLayer(_state);

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void EndLayer() => NativeMethods.EndLayer(_state);

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void SetClip(PixelClip clip) => NativeMethods.SetScissor(_state, clip.Left, clip.Top, clip.Width, clip.Height);

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void ClearClip() => NativeMethods.SetScissor(_state, 0, 0, NoClip, NoClip);

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Draw(int texture, bool smooth, int first, int count) => NativeMethods.Draw(_state, texture, smooth, first, count);

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void EndFrame() => NativeMethods.EndFrame(_state);

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Task SettleAsync(CancellationToken cancellationToken) => NativeMethods.SettleAsync(_state).WaitAsync(cancellationToken);

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void ReadPixels(Span<byte> destination) => NativeMethods.ReadPixels(_state, destination);

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool TryFill(ReadOnlySpan<float> edges, float shiftX, float shiftY, int width, int height, Span<byte> coverage) =>
        _filler.TryFill(edges, shiftX, shiftY, width, height, coverage);

    /// <inheritdoc/>
    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
        {
            return;
        }

        NativeMethods.Dispose(_state);
        _state.Dispose();
        _filler.Dispose();
    }

    /// <summary>Gives the page memory it only reads. The interop passes a view of memory only as a span that could be written.</summary>
    /// <param name="bytes">The bytes.</param>
    /// <returns>The same bytes.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static Span<byte> Readable(ReadOnlySpan<byte> bytes) => MemoryMarshal.CreateSpan(ref MemoryMarshal.GetReference(bytes), bytes.Length);
}
