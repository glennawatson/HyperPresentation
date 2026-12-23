// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Automation;

/// <summary>One thing a test asked a page to do, waiting on the window's thread until the window is ready for it.</summary>
/// <remarks>Internal: the way steps are tried is not part of what a test depends on.</remarks>
internal interface IUiStep
{
    /// <summary>Tries the step. Called on the window's thread after each pump of its events.</summary>
    /// <returns><see langword="true"/> when the step is over and the page can forget it.</returns>
    bool Run();

    /// <summary>Ends the step with a failure, as when the window closes under it.</summary>
    /// <param name="failure">Why it cannot go ahead.</param>
    void Fail(Exception failure);
}
