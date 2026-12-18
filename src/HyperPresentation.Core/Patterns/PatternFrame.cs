// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Generic;

namespace HyperPresentation.Core.Patterns;

/// <summary>One group, or the whole pattern, while it is read. Frames are kept on a list, so groups need no recursion.</summary>
internal sealed class PatternFrame
{
    /// <summary>Gets the branches already ended by <c>|</c>.</summary>
    internal List<List<PatternStep>> Branches { get; } = [];

    /// <summary>Gets the branch being read.</summary>
    internal List<PatternStep> Current { get; } = [];

    /// <summary>Gets or sets where the last thing a repetition can follow starts, or -1.</summary>
    internal int AtomStart { get; set; } = -1;

    /// <summary>Gets or sets a value indicating whether the last thing can match no characters.</summary>
    internal bool AtomEmpty { get; set; } = true;

    /// <summary>Gets or sets a value indicating whether everything before the last thing can match no characters.</summary>
    internal bool BranchEmpty { get; set; } = true;

    /// <summary>Gets or sets a value indicating whether an ended branch can match no characters.</summary>
    internal bool AnyEmpty { get; set; }
}
