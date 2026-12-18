// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Painting;

/// <summary>Where one bar of a bar chart stands across the plot.</summary>
/// <param name="X">The bar's left, from the plot's left.</param>
/// <param name="Width">The bar's width.</param>
[DebuggerDisplay("ChartBar: {X}, {Width} wide")]
public readonly record struct ChartBar(double X, double Width);
