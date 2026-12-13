// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Painting;

/// <summary>What a step indicator shows.</summary>
/// <param name="Steps">The names of the steps shown.</param>
/// <param name="Current">The step the user is on, from 0; the number of steps once all are done.</param>
/// <param name="Hover">The step under the pointer that the user can go to, or -1.</param>
/// <param name="Texts">The step numbers' text, kept between frames.</param>
[DebuggerDisplay("StepIndicatorContent: step {Current}")]
public readonly record struct StepIndicatorContent(IReadOnlyList<string> Steps, int Current, int Hover, NumberTexts Texts);
