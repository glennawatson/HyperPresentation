// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Rendering.Cpu;
using HyperPresentation.Windowing.Rendering;
using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Automation;

/// <summary>Turns the frames a window draws on the CPU into pictures a test can keep or compare.</summary>
public static class UiPictures
{
    /// <summary>The bytes of one pixel.</summary>
    private const int PixelBytes = 4;

    /// <summary>The place of the red byte in an RGBA pixel, and of the blue byte in a BGRA one.</summary>
    private const int Red = 0;

    /// <summary>The place of the green byte.</summary>
    private const int Green = 1;

    /// <summary>The place of the blue byte in an RGBA pixel, and of the red byte in a BGRA one.</summary>
    private const int Blue = 2;

    /// <summary>The place of the alpha byte.</summary>
    private const int Alpha = 3;

    /// <summary>Copies the frame a window last drew, when it draws on the CPU.</summary>
    /// <param name="backend">What the window draws on.</param>
    /// <returns>The picture, as RGBA.</returns>
    /// <exception cref="NotSupportedException">The window draws on a GPU, which keeps no copy of its frame.</exception>
    public static ClipboardImage Capture(IRenderBackend backend)
    {
        ArgumentNullException.ThrowIfNull(backend);
        if (backend is not CpuRenderBackend cpu)
        {
            throw new NotSupportedException($"A picture can be taken only of a window that draws on the CPU, and this one draws on {backend.Kind}. Open it with RenderBackendPreference.Cpu.");
        }

        var grid = cpu.Grid;
        return new(grid.Width, grid.Height, ToRgba(cpu.FramePixels));
    }

    /// <summary>Copies a frame of premultiplied BGRA pixels as plain RGBA, the order picture files use.</summary>
    /// <param name="frame">The frame; bytes past its last whole pixel are left out.</param>
    /// <returns>The pixels as RGBA with colours not multiplied by their alpha.</returns>
    public static byte[] ToRgba(ReadOnlySpan<byte> frame)
    {
        var rgba = new byte[frame.Length - (frame.Length % PixelBytes)];
        for (var i = 0; i < rgba.Length; i += PixelBytes)
        {
            var alpha = frame[i + Alpha];
            rgba[i + Red] = Plain(frame[i + Blue], alpha);
            rgba[i + Green] = Plain(frame[i + Green], alpha);
            rgba[i + Blue] = Plain(frame[i + Red], alpha);
            rgba[i + Alpha] = alpha;
        }

        return rgba;
    }

    /// <summary>Takes the alpha back out of a colour that was multiplied by it.</summary>
    /// <param name="value">The multiplied colour.</param>
    /// <param name="alpha">The alpha.</param>
    /// <returns>The plain colour.</returns>
    internal static byte Plain(byte value, byte alpha) => alpha switch
    {
        byte.MaxValue => value,
        0 => 0,
        _ => (byte)Math.Min(byte.MaxValue, ((value * byte.MaxValue) + (alpha >> 1)) / alpha),
    };
}
