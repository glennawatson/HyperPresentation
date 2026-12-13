// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Controls.Declarative;

namespace HyperPresentation.Controls.Elements;

/// <summary>One page of a <see cref="TabView"/>: a column of controls under a tab with its header.</summary>
[GeneratedElement(ElementShape.Children, Orientation.Vertical)]
[DebuggerDisplay("TabPage {Name}: {Header}")]
public sealed partial class TabPage
{
    /// <summary>Gets or sets the text of the page's tab.</summary>
    [DisplayText]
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
