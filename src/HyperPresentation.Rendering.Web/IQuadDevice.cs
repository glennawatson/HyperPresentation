// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Rendering.Web;

/// <summary>
/// Everything the browser backend asks of a GPU: textures for tiles, and frames drawn as runs of quads with a clip and one layer.
/// <see cref="PageQuadDevice"/> answers with the WebGPU or WebGL 2 context of a canvas; a test gives the backend its own to see what a frame
/// asks for. Every call belongs to the page's thread.
/// </summary>
public interface IQuadDevice : IDisposable
{
    /// <summary>Gets which GPU interface the device draws with.</summary>
    RenderBackendKind Kind { get; }

    /// <summary>Gets a value indicating whether the browser took the device away, so nothing can be drawn with it.</summary>
    bool IsLost { get; }

    /// <summary>Changes the size of the frame.</summary>
    /// <param name="width">The width in pixels.</param>
    /// <param name="height">The height in pixels.</param>
    void Resize(int width, int height);

    /// <summary>Makes an empty texture.</summary>
    /// <param name="width">The width in pixels.</param>
    /// <param name="height">The height in pixels.</param>
    /// <returns>The texture's number, which is above <see cref="QuadTextures.White"/>.</returns>
    int CreateTexture(int width, int height);

    /// <summary>Copies premultiplied BGRA pixels into a texture.</summary>
    /// <param name="texture">The texture's number.</param>
    /// <param name="size">The size of the texture in pixels.</param>
    /// <param name="stride">The bytes per line of <paramref name="pixels"/>.</param>
    /// <param name="pixels">The pixels.</param>
    void UploadTexture(int texture, SurfaceSize size, int stride, ReadOnlySpan<byte> pixels);

    /// <summary>Releases a texture.</summary>
    /// <param name="texture">The texture's number.</param>
    void DeleteTexture(int texture);

    /// <summary>Starts a frame and gives the GPU its vertices.</summary>
    /// <param name="vertices">The frame's vertices.</param>
    void BeginFrame(ReadOnlySpan<QuadVertex> vertices);

    /// <summary>Clears the frame, or the layer when one is open, to a colour.</summary>
    /// <param name="argb">The colour as 0xAARRGGBB.</param>
    void Clear(uint argb);

    /// <summary>Starts drawing into the layer, which begins transparent.</summary>
    void BeginLayer();

    /// <summary>Goes back to drawing into the frame.</summary>
    void EndLayer();

    /// <summary>Limits drawing to a rectangle of the frame.</summary>
    /// <param name="clip">The rectangle in pixels.</param>
    void SetClip(PixelClip clip);

    /// <summary>Lets drawing reach the whole frame again.</summary>
    void ClearClip();

    /// <summary>Draws a run of the frame's vertices.</summary>
    /// <param name="texture">The texture's number, <see cref="QuadTextures.White"/> for a solid fill or <see cref="QuadTextures.Layer"/> for the layer.</param>
    /// <param name="smooth">Whether the texture is sampled smoothly.</param>
    /// <param name="first">The first vertex.</param>
    /// <param name="count">The number of vertices.</param>
    void Draw(int texture, bool smooth, int first, int count);

    /// <summary>Ends the frame, which the browser then shows.</summary>
    void EndFrame();

    /// <summary>Waits until the frame last drawn can be read back. WebGPU hands a frame over only after a wait; WebGL 2 has it at once.</summary>
    /// <param name="cancellationToken">Cancels the wait.</param>
    /// <returns>A task that completes when <see cref="ReadPixels"/> gives the frame last drawn.</returns>
    Task SettleAsync(CancellationToken cancellationToken);

    /// <summary>Reads the frame as premultiplied BGRA with the top line first, the layout the CPU backend uses.</summary>
    /// <param name="destination">Receives the pixels.</param>
    void ReadPixels(Span<byte> destination);
}
