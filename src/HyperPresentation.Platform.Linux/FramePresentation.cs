// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Platform.Linux;

/// <summary>Decides whether a Linux window hands a drawn frame to the display server.</summary>
internal static class FramePresentation
{
    /// <summary>Tells whether a frame can be handed to the display server.</summary>
    /// <param name="disposed">Whether the window is disposed, which another thread can do while a frame is on its way.</param>
    /// <param name="canSend">Whether the connection still takes requests.</param>
    /// <param name="size">The size of the frame.</param>
    /// <returns><see langword="true"/> when the frame can be shown.</returns>
    internal static bool CanPresent(bool disposed, bool canSend, SurfaceSize size) => !disposed && canSend && !size.IsEmpty;
}
