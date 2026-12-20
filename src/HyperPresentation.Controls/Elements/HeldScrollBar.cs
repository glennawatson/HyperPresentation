// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Elements;

/// <summary>A press held on the scroll bar of a list, a view of rows or a scrolled view.</summary>
/// <param name="Part">The bar.</param>
/// <param name="Grab">How far into the thumb the press landed, or <see langword="null"/> for a press on the track.</param>
[DebuggerDisplay("HeldScrollBar: {Part}, {Grab}")]
internal readonly record struct HeldScrollBar(ScrollBarPart Part, double? Grab);
