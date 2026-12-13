// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Elements;

/// <summary>A picture that changes, such as video an app decodes itself, which an <see cref="ImageView"/> copies when its frame version changes.</summary>
public interface IFrameSource
{
    /// <summary>Gets the width of the pictures in pixels, or zero when there is none.</summary>
    int FrameWidth { get; }

    /// <summary>Gets the height of the pictures in pixels, or zero when there is none.</summary>
    int FrameHeight { get; }

    /// <summary>Copies the latest picture as premultiplied blue, green, red and alpha bytes, row after row with no padding.</summary>
    /// <param name="destination">Receives the picture; it holds exactly <see cref="FrameWidth"/> times <see cref="FrameHeight"/> times four bytes.</param>
    /// <returns><see langword="true"/> when a picture was copied.</returns>
    bool TryCopyFrame(Span<byte> destination);
}
