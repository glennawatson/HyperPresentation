// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Platform.Browser;

/// <summary>What the browser's video decoder is told of a video before its first packet.</summary>
/// <param name="Codec">The codec as the browser names it, such as <c>avc1.64001f</c> or <c>vp8</c>.</param>
/// <param name="Width">The width of the pictures.</param>
/// <param name="Height">The height of the pictures.</param>
/// <param name="Description">What the codec needs before its first packet, or empty for a codec that needs nothing.</param>
[DebuggerDisplay("BrowserVideoSettings: {Codec} {Width} x {Height}")]
public readonly record struct BrowserVideoSettings(string Codec, int Width, int Height, ReadOnlyMemory<byte> Description);
