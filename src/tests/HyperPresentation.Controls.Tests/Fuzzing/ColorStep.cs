// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>One step of a gesture on a colour editor.</summary>
/// <param name="Kind">What the step does: a press, a move, a release, a key on the area, a key on the bar, or a colour chosen from code.</param>
/// <param name="Across">Where across the window it is, from 0 to 1000.</param>
/// <param name="Down">Where down the window it is, from 0 to 1000.</param>
internal readonly record struct ColorStep(int Kind, int Across, int Down);
