// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Painting;

/// <summary>What a range slider shows.</summary>
/// <param name="Lower">The lower end as a share of the range, from 0 to 1.</param>
/// <param name="Upper">The upper end as a share of the range, from 0 to 1.</param>
/// <param name="IsUpperActive">Whether the keyboard is on the upper handle rather than the lower.</param>
/// <param name="Hover">The handle under the pointer: 0 for the lower, 1 for the upper, -1 for neither.</param>
/// <param name="Steps">The steps along the range for ticks, or 0 for none.</param>
[DebuggerDisplay("RangeSliderContent: {Lower} to {Upper}")]
public readonly record struct RangeSliderContent(double Lower, double Upper, bool IsUpperActive, int Hover, int Steps);
