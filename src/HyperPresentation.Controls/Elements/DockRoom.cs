// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Elements;

/// <summary>What a dock panel's docked children take while it is measured.</summary>
/// <param name="UsedWidth">The width the left and right children take, with their gaps.</param>
/// <param name="UsedHeight">The height the top and bottom children take, with their gaps.</param>
/// <param name="MostWidth">The widest a top or bottom child needs the panel, with the sides docked before it.</param>
/// <param name="MostHeight">The tallest a left or right child needs the panel, with the bands docked before it.</param>
[DebuggerDisplay("DockRoom: {UsedWidth} x {UsedHeight}")]
internal readonly record struct DockRoom(double UsedWidth, double UsedHeight, double MostWidth, double MostHeight);
