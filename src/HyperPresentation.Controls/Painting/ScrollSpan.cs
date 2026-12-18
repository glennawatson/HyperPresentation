// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Painting;

/// <summary>Which part of its whole a scrolled view shows, and which way the bar that shows it runs.</summary>
/// <param name="Start">Where the view starts, as a share of the whole.</param>
/// <param name="Length">How much of the whole the view shows, as a share; 1 or more when it shows everything.</param>
/// <param name="IsVertical">Whether the bar runs down; otherwise it runs across.</param>
[DebuggerDisplay("ScrollSpan: {Start} for {Length}")]
public readonly record struct ScrollSpan(double Start, double Length, bool IsVertical);
