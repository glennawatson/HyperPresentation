// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices.JavaScript;

namespace HyperPresentation.Rendering.Web;

/// <summary>
/// The functions of the page's quad devices. <c>WebGl2.js</c> and <c>WebGpu.js</c> each make a device's state, and
/// <c>QuadDevice.js</c> passes every other call to the module that made the state it is given.
/// </summary>
internal static partial class NativeMethods
{
    /// <summary>The name the module that passes calls on is imported under.</summary>
    internal const string Module = "hyperpresentation.quads";

    /// <summary>The name the WebGL 2 module is imported under.</summary>
    internal const string WebGl2Module = "hyperpresentation.webgl2";

    /// <summary>The name the WebGPU module is imported under.</summary>
    internal const string WebGpuModule = "hyperpresentation.webgpu";

    /// <summary>Makes the WebGL 2 device of a canvas.</summary>
    /// <param name="canvas">The canvas element.</param>
    /// <param name="keepsFrame">Whether the canvas keeps its frame after the browser shows it, so it can be read back later.</param>
    /// <returns>The device's state, or <see langword="null"/> when the browser gives the canvas no WebGL 2 context.</returns>
    [JSImport("create", WebGl2Module)]
    internal static partial JSObject? CreateWebGl2(JSObject canvas, bool keepsFrame);

    /// <summary>Makes the WebGPU device of a canvas.</summary>
    /// <param name="canvas">The canvas element.</param>
    /// <param name="keepsFrame">Whether the canvas keeps a copy of its frame after the browser shows it, so it can be read back later.</param>
    /// <returns>The device's state, or <see langword="null"/> when there is no GPU device or the canvas gives no WebGPU context.</returns>
    [JSImport("create", WebGpuModule)]
    internal static partial JSObject? CreateWebGpu(JSObject canvas, bool keepsFrame);

    /// <summary>Asks the browser for its WebGPU device, which every canvas of the page then shares.</summary>
    /// <returns>A task that gives <see langword="true"/> when the browser has a device to draw with.</returns>
    [JSImport("prepare", WebGpuModule)]
    internal static partial Task<bool> PrepareWebGpuAsync();

    /// <summary>Gets whether the browser took the context away.</summary>
    /// <param name="state">The device's state.</param>
    /// <returns><see langword="true"/> when the context is lost.</returns>
    [JSImport("isLost", Module)]
    internal static partial bool IsLost(JSObject state);

    /// <summary>Changes the size of the canvas's frame.</summary>
    /// <param name="state">The device's state.</param>
    /// <param name="width">The width in pixels.</param>
    /// <param name="height">The height in pixels.</param>
    [JSImport("resize", Module)]
    internal static partial void Resize(JSObject state, int width, int height);

    /// <summary>Makes an empty texture.</summary>
    /// <param name="state">The device's state.</param>
    /// <param name="width">The width in pixels.</param>
    /// <param name="height">The height in pixels.</param>
    /// <returns>The texture's number.</returns>
    [JSImport("createTexture", Module)]
    internal static partial int CreateTexture(JSObject state, int width, int height);

    /// <summary>Copies pixels into a texture.</summary>
    /// <param name="state">The device's state.</param>
    /// <param name="texture">The texture's number.</param>
    /// <param name="width">The width in pixels.</param>
    /// <param name="height">The height in pixels.</param>
    /// <param name="stride">The bytes per line.</param>
    /// <param name="pixels">The pixels, which the page only reads.</param>
    [JSImport("uploadTexture", Module)]
    internal static partial void UploadTexture(JSObject state, int texture, int width, int height, int stride, [JSMarshalAs<JSType.MemoryView>] Span<byte> pixels);

    /// <summary>Releases a texture.</summary>
    /// <param name="state">The device's state.</param>
    /// <param name="texture">The texture's number.</param>
    [JSImport("deleteTexture", Module)]
    internal static partial void DeleteTexture(JSObject state, int texture);

    /// <summary>Starts a frame and gives the GPU its vertices.</summary>
    /// <param name="state">The device's state.</param>
    /// <param name="vertices">The vertices as bytes, which the page only reads.</param>
    [JSImport("beginFrame", Module)]
    internal static partial void BeginFrame(JSObject state, [JSMarshalAs<JSType.MemoryView>] Span<byte> vertices);

    /// <summary>Clears what is being drawn into.</summary>
    /// <param name="state">The device's state.</param>
    /// <param name="argb">The colour as 0xAARRGGBB, in the bits of an int.</param>
    [JSImport("clear", Module)]
    internal static partial void Clear(JSObject state, int argb);

    /// <summary>Starts drawing into the layer.</summary>
    /// <param name="state">The device's state.</param>
    [JSImport("beginLayer", Module)]
    internal static partial void BeginLayer(JSObject state);

    /// <summary>Goes back to drawing into the frame.</summary>
    /// <param name="state">The device's state.</param>
    [JSImport("endLayer", Module)]
    internal static partial void EndLayer(JSObject state);

    /// <summary>Limits drawing to a rectangle, or lets it reach the whole frame when the width is negative.</summary>
    /// <param name="state">The device's state.</param>
    /// <param name="left">The left edge in pixels.</param>
    /// <param name="top">The top edge in pixels.</param>
    /// <param name="width">The width in pixels.</param>
    /// <param name="height">The height in pixels.</param>
    [JSImport("setScissor", Module)]
    internal static partial void SetScissor(JSObject state, int left, int top, int width, int height);

    /// <summary>Draws a run of vertices.</summary>
    /// <param name="state">The device's state.</param>
    /// <param name="texture">The texture's number.</param>
    /// <param name="smooth">Whether the texture is sampled smoothly.</param>
    /// <param name="first">The first vertex.</param>
    /// <param name="count">The number of vertices.</param>
    [JSImport("draw", Module)]
    internal static partial void Draw(JSObject state, int texture, bool smooth, int first, int count);

    /// <summary>Ends the frame.</summary>
    /// <param name="state">The device's state.</param>
    [JSImport("endFrame", Module)]
    internal static partial void EndFrame(JSObject state);

    /// <summary>Waits until the frame last drawn can be read back.</summary>
    /// <param name="state">The device's state.</param>
    /// <returns>A task that completes when the frame can be read.</returns>
    [JSImport("settle", Module)]
    internal static partial Task SettleAsync(JSObject state);

    /// <summary>Makes the state of the page's outline filler: a small canvas kept in memory, made the first time it is used.</summary>
    /// <returns>The filler's state in the page.</returns>
    [JSImport("coverageOpen", Module)]
    internal static partial JSObject CoverageOpen();

    /// <summary>Fills straight edges by the non-zero rule with the page's canvas and reads each pixel's coverage back.</summary>
    /// <param name="filler">The filler's state.</param>
    /// <param name="edges">The bytes of the edges: four 32-bit floats each.</param>
    /// <param name="shiftX">What to add to every horizontal position.</param>
    /// <param name="shiftY">What to add to every vertical position.</param>
    /// <param name="width">The coverage's width.</param>
    /// <param name="height">The coverage's height.</param>
    /// <param name="coverage">Receives one byte for each pixel.</param>
    /// <returns><see langword="false"/> when the browser gave no canvas to fill with.</returns>
    [JSImport("coverageFill", Module)]
    internal static partial bool CoverageFill(
        JSObject filler,
        [JSMarshalAs<JSType.MemoryView>] Span<byte> edges,
        float shiftX,
        float shiftY,
        int width,
        int height,
        [JSMarshalAs<JSType.MemoryView>] Span<byte> coverage);

    /// <summary>Reads the frame as premultiplied BGRA with the top line first.</summary>
    /// <param name="state">The device's state.</param>
    /// <param name="destination">Receives the pixels.</param>
    [JSImport("readPixels", Module)]
    internal static partial void ReadPixels(JSObject state, [JSMarshalAs<JSType.MemoryView>] Span<byte> destination);

    /// <summary>Releases everything the device made.</summary>
    /// <param name="state">The device's state.</param>
    [JSImport("dispose", Module)]
    internal static partial void Dispose(JSObject state);
}
