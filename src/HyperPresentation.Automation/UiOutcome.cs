// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Automation;

/// <summary>How one try of a step ended.</summary>
/// <remarks>Internal: the way steps are tried is not part of what a test depends on.</remarks>
internal enum UiOutcome
{
    /// <summary>The window is not ready for the step; it is tried again after the window next changes.</summary>
    Retry = 0,

    /// <summary>The step gave the window input; it is finished once the window has come to rest.</summary>
    Acted = 1,

    /// <summary>The step is finished.</summary>
    Done = 2,
}
