// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Core.Accessibility;

namespace HyperPresentation.Automation;

/// <summary>What one step remembers from one try to the next.</summary>
/// <remarks>Internal: the way steps are tried is not part of what a test depends on.</remarks>
[DebuggerDisplay("UiStepMemo: {Reason}")]
internal sealed class UiStepMemo
{
    /// <summary>Gets or sets why the last try could not go ahead, which a timeout reports.</summary>
    internal string Reason { get; set; } = "the window has not come to rest";

    /// <summary>Gets or sets the number of the element the last try saw, or -1.</summary>
    internal int SeenId { get; set; } = -1;

    /// <summary>Gets or sets where that element was.</summary>
    internal AccessibleBounds SeenBounds { get; set; }

    /// <summary>Gets or sets a value indicating whether the step has given its input and waits for the window to come to rest.</summary>
    internal bool HasActed { get; set; }

    /// <summary>Gets or sets a value indicating whether the step has clicked and waits to see the element change.</summary>
    internal bool HasPressed { get; set; }
}
