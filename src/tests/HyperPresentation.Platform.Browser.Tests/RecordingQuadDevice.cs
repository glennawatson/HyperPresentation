// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Rendering.Web;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Platform.Browser.Tests;

/// <summary>A quad device that draws nothing and notes each call it is given, so a test reads what a frame asked of the GPU.</summary>
internal sealed class RecordingQuadDevice : IQuadDevice
{
    /// <summary>The number the next texture gets.</summary>
    private int _nextTexture = 1;

    /// <inheritdoc/>
    public RenderBackendKind Kind { get; init; } = RenderBackendKind.WebGl;

    /// <inheritdoc/>
    public bool IsLost { get; set; }

    /// <summary>Gets the calls so far, each as its name and arguments.</summary>
    public List<string> Calls { get; } = [];

    /// <summary>Gets a value indicating whether the device was disposed.</summary>
    public bool IsDisposed { get; private set; }

    /// <summary>Gets or sets the byte every pixel read back holds.</summary>
    public byte ReadBack { get; set; }

    /// <inheritdoc/>
    public void Resize(int width, int height) => Note($"resize {width} {height}");

    /// <inheritdoc/>
    public int CreateTexture(int width, int height)
    {
        var texture = _nextTexture++;
        Note($"create {texture} {width} {height}");
        return texture;
    }

    /// <inheritdoc/>
    public void UploadTexture(int texture, SurfaceSize size, int stride, ReadOnlySpan<byte> pixels) =>
        Note($"upload {texture} {size.Width} {size.Height} {stride} {pixels.Length}");

    /// <inheritdoc/>
    public void DeleteTexture(int texture) => Note($"delete {texture}");

    /// <inheritdoc/>
    public void BeginFrame(ReadOnlySpan<QuadVertex> vertices) => Note($"begin {vertices.Length}");

    /// <inheritdoc/>
    public void Clear(uint argb) => Note($"clear {argb:X8}");

    /// <inheritdoc/>
    public void BeginLayer() => Note("layer begin");

    /// <inheritdoc/>
    public void EndLayer() => Note("layer end");

    /// <inheritdoc/>
    public void SetClip(PixelClip clip) => Note($"clip {clip.Left} {clip.Top} {clip.Width} {clip.Height}");

    /// <inheritdoc/>
    public void ClearClip() => Note("clip none");

    /// <inheritdoc/>
    public void Draw(int texture, bool smooth, int first, int count) => Note($"draw {texture} {(smooth ? "smooth" : "sharp")} {first} {count}");

    /// <inheritdoc/>
    public void EndFrame() => Note("end");

    /// <inheritdoc/>
    public Task SettleAsync(CancellationToken cancellationToken)
    {
        Note("settle");
        return cancellationToken.IsCancellationRequested ? Task.FromCanceled(cancellationToken) : Task.CompletedTask;
    }

    /// <inheritdoc/>
    public void ReadPixels(Span<byte> destination)
    {
        Note($"read {destination.Length}");
        destination.Fill(ReadBack);
    }

    /// <inheritdoc/>
    public void Dispose() => IsDisposed = true;

    /// <summary>Notes one call.</summary>
    /// <param name="call">The call's name and arguments.</param>
    private void Note(string call) => Calls.Add(call);
}
