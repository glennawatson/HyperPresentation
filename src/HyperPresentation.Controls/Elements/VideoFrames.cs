// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers;

namespace HyperPresentation.Controls.Elements;

/// <summary>Gives back the frames of a video.</summary>
internal static class VideoFrames
{
    /// <summary>Returns a picture buffer when there is one.</summary>
    /// <param name="pixels">The buffer to release.</param>
    internal static void Return(byte[]? pixels)
    {
        if (pixels is not null)
        {
            ArrayPool<byte>.Shared.Return(pixels);
        }
    }
}
