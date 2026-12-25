// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Platform.Browser;

/// <summary>A picture the browser's video decoder has ready, whose pixels the page holds until they are copied or dropped.</summary>
/// <param name="Id">The number the page knows the picture by.</param>
/// <param name="Width">The picture's width in pixels.</param>
/// <param name="Height">The picture's height in pixels.</param>
/// <param name="Time">When the picture is shown, in seconds from the start of the video.</param>
[DebuggerDisplay("BrowserPicture {Id}: {Width} x {Height} at {Time} s")]
public readonly record struct BrowserPicture(int Id, int Width, int Height, double Time);
