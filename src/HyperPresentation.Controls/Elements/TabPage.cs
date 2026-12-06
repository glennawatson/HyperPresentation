// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Elements;

/// <summary>One page of a <see cref="TabView"/>: a column of controls under a tab with its header.</summary>
[DebuggerDisplay("TabPage {Name}: {Header}")]
public sealed class TabPage : Panel
{
    /// <summary>Initializes a new instance of the <see cref="TabPage"/> class.</summary>
    public TabPage()
        : base(Orientation.Vertical)
    {
    }

    /// <summary>Gets or sets the text of the page's tab.</summary>
    public string Header
    {
        get;
        set => SetLayout(ref field, value ?? string.Empty);
    } = string.Empty;

    /// <summary>Gets or sets a value indicating whether the page's tab has a close button, which asks the tab view to close it.</summary>
    public bool IsClosable
    {
        get;
        set => SetLayout(ref field, value);
    }
}
