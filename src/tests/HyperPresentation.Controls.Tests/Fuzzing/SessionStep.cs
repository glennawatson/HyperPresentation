// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Core.Input;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>One step of a session.</summary>
/// <param name="Act">What happens.</param>
/// <param name="Pick">Chooses a part.</param>
/// <param name="Other">Chooses the rest.</param>
/// <param name="Key">The key.</param>
/// <param name="Held">The modifiers held.</param>
/// <param name="Way">Chooses how the step is taken.</param>
/// <param name="Odd">Whether it is taken the unusual way.</param>
internal sealed record SessionStep(Act Act, int Pick, int Other, Key Key, KeyModifiers Held, int Way, bool Odd);
