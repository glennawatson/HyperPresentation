// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Icons;

/// <summary>One image of a window icon's data.</summary>
/// <param name="Size">The side in pixels.</param>
/// <param name="Offset">Where its pixels start in the data, in bytes.</param>
[DebuggerDisplay("WindowIconImage {Size} at {Offset}")]
public readonly record struct WindowIconImage(int Size, int Offset);
