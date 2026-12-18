// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Platform.Linux.Wayland;

/// <summary>One pointer picture from a cursor theme.</summary>
/// <param name="Width">The width in pixels.</param>
/// <param name="Height">The height in pixels.</param>
/// <param name="HotX">The pixel across that marks the point.</param>
/// <param name="HotY">The pixel down that marks the point.</param>
/// <param name="Pixels">The pixels, four bytes each with colour already multiplied by opacity.</param>
internal sealed record XcursorImage(int Width, int Height, int HotX, int HotY, byte[] Pixels);
