// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Sheets;

namespace HyperPresentation.Controls.Tests;

/// <summary>A turn, and two places to look at half way through it.</summary>
/// <param name="Turn">The turn.</param>
/// <param name="ReachedX">Across to a place that shows the sheet reached.</param>
/// <param name="ReachedY">Down to it.</param>
/// <param name="LeftX">Across to a place the sheet reached does not show at yet.</param>
/// <param name="LeftY">Down to that place.</param>
/// <param name="Left">What shows there: the sheet left, or neither.</param>
public sealed record HalfwayCase(SheetTurn Turn, int ReachedX, int ReachedY, int LeftX, int LeftY, int Left);
