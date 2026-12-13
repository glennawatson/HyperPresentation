// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Painting;

/// <summary>What a carousel's strip shows.</summary>
/// <param name="Count">The number of children.</param>
/// <param name="Index">The child shown, from 0.</param>
/// <param name="Hover">The part of the strip under the pointer.</param>
/// <param name="IsLooping">Whether moving on from the last child goes to the first.</param>
/// <param name="Texts">The position's text, kept between frames.</param>
[DebuggerDisplay("CarouselContent: {Index} of {Count}")]
public readonly record struct CarouselContent(int Count, int Index, int Hover, bool IsLooping, NumberTexts Texts);
