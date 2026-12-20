// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Elements;

/// <summary>Names one scroll bar in a tree: the one under the pointer, or the one it holds.</summary>
/// <param name="Element">What the bar scrolls.</param>
/// <param name="Axis">Which of its bars it is.</param>
[DebuggerDisplay("ScrollBarPart: {Axis} of {Element.Name}")]
internal readonly record struct ScrollBarPart(IElement Element, Orientation Axis);
