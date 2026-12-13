// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>A point in the test window, in whole device pixels as pointer events carry them.</summary>
/// <param name="X">The x.</param>
/// <param name="Y">The y.</param>
public readonly record struct InkGesturePoint(int X, int Y);
