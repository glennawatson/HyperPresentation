// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Core.Accessibility;

namespace HyperPresentation.Automation;

/// <summary>The lists one search of a tree fills, kept between searches so a search allocates only the elements it reads.</summary>
[DebuggerDisplay("UiSearchScratch: {Found.Count} found")]
public sealed class UiSearchScratch
{
    /// <summary>Gets the elements the last search found, in the order a reader meets them.</summary>
    public List<AccessibleNode> Found { get; } = [];

    /// <summary>Gets the numbers of the elements still to read.</summary>
    /// <remarks>Internal: a search leaves it half used, which no caller should read.</remarks>
    internal Stack<int> Pending { get; } = [];

    /// <summary>Gets the numbers of the elements already read, so a tree that loops back on itself is read once.</summary>
    /// <remarks>Internal: a search leaves it half used, which no caller should read.</remarks>
    internal HashSet<int> Visited { get; } = [];
}
