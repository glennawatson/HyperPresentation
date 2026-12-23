// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Automation;

/// <summary>One try of a step, on the window's thread with the window at rest.</summary>
/// <typeparam name="TResult">The type of what the step gives back.</typeparam>
/// <param name="memo">What the step remembers between tries; a try that cannot go ahead says why in it.</param>
/// <param name="result">What the step gives back, when it ended.</param>
/// <returns>How the try ended.</returns>
/// <remarks>Internal: the way steps are tried is not part of what a test depends on.</remarks>
internal delegate UiOutcome UiAttempt<TResult>(UiStepMemo memo, out TResult result);
