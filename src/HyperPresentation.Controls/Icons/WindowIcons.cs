// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers.Binary;

namespace HyperPresentation.Controls.Icons;

/// <summary>
/// Reads the pixels of a window's icon, which the build writes as <c>_NET_WM_ICON</c> holds them
/// (<see href="https://specifications.freedesktop.org/wm/latest/ar01s05.html"/>): for each image its width, its height and then its rows
/// of ARGB pixels with straight alpha, all as 32 bit little-endian numbers.
/// </summary>
public static class WindowIcons
{
    /// <summary>The widest image accepted.</summary>
    public static readonly int MostSize = 512;

    /// <summary>The bytes of one number.</summary>
    private const int NumberBytes = sizeof(uint);

    /// <summary>The bytes of an image's width and height.</summary>
    private const int HeaderBytes = NumberBytes + NumberBytes;

    /// <summary>Finds the images in the data.</summary>
    /// <param name="data">The data.</param>
    /// <returns>The images; empty when the data is empty or is not whole square images.</returns>
    public static WindowIconImage[] Images(ReadOnlySpan<byte> data)
    {
        var images = new List<WindowIconImage>();
        var at = 0;
        while (at < data.Length)
        {
            if (data.Length - at < HeaderBytes)
            {
                return [];
            }

            var width = BinaryPrimitives.ReadInt32LittleEndian(data.Slice(at));
            var height = BinaryPrimitives.ReadInt32LittleEndian(data.Slice(at + NumberBytes));
            if (width != height || width <= 0 || width > MostSize || data.Length - at - HeaderBytes < width * height * NumberBytes)
            {
                return [];
            }

            images.Add(new(width, at + HeaderBytes));
            at += HeaderBytes + (width * height * NumberBytes);
        }

        return [.. images];
    }
}
