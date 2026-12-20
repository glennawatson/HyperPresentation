// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Elements;

/// <summary>Rows that say when the person nears their end, so that more can be loaded before they get there.</summary>
public interface IEndRows : IElement
{
    /// <summary>Gets or sets how many rows before the end <see cref="EndNeared"/> tells; 0 for as many as are in view.</summary>
    int LoadAheadRows { get; set; }

    /// <summary>
    /// Gets a signal of how many items there are, each time the person nears the end of them. It tells once until there are more
    /// items or the person moves away, and tells an empty list when it is first shown. Add the next items when it does.
    /// </summary>
    IObservable<int> EndNeared { get; }

    /// <summary>Gets what keeps watch for the end.</summary>
    EndWatch EndWatch { get; }
}
