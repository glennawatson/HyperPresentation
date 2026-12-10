// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Rendering.Direct3D;

/// <summary>Turns a colour into the four premultiplied floats Direct3D clears a render target to. Shared with the Direct3D 12 backend as source.</summary>
internal static class ClearColor
{
    /// <summary>The floats of a clear colour: red, green, blue and alpha.</summary>
    internal const int Channels = 4;

    /// <summary>The largest value of one channel of a colour.</summary>
    private const float ChannelMax = 255F;

    /// <summary>The mask of one channel of a colour.</summary>
    private const uint ChannelMask = 0xFF;

    /// <summary>The shift of the red channel in a colour.</summary>
    private const int RedShift = 16;

    /// <summary>The shift of the green channel in a colour.</summary>
    private const int GreenShift = 8;

    /// <summary>The shift of the alpha channel in a colour.</summary>
    private const int AlphaShift = 24;

    /// <summary>Writes a colour as premultiplied red, green, blue and alpha floats from 0 to 1.</summary>
    /// <param name="argb">The colour as 0xAARRGGBB.</param>
    /// <param name="color">Receives the four floats.</param>
    internal static void Fill(uint argb, Span<float> color)
    {
        var premultiplied = PremultipliedColor.FromArgb(argb);
        color[3] = (premultiplied >> AlphaShift) / ChannelMax;
        color[0] = ((premultiplied >> RedShift) & ChannelMask) / ChannelMax;
        color[1] = ((premultiplied >> GreenShift) & ChannelMask) / ChannelMax;
        color[2] = (premultiplied & ChannelMask) / ChannelMax;
    }
}
