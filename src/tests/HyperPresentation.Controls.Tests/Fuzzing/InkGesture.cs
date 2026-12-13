// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>One gesture on an ink pad: a press, the moves while held, and the release.</summary>
/// <param name="Down">Where the button goes down.</param>
/// <param name="Moves">Where the pointer moves while it is held.</param>
/// <param name="Up">Where the button comes up.</param>
public sealed record InkGesture(InkGesturePoint Down, InkGesturePoint[] Moves, InkGesturePoint Up);
