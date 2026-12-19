// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Elements;

/// <summary>One page of a <see cref="TabView"/>: a column of controls under a tab with its header.</summary>
[DebuggerDisplay("TabPage {Name}: {Header}")]
public sealed partial class TabPage : IGenerated, IPanel
{
    /// <summary>Gets or sets the text of the page's tab.</summary>
    [System.ComponentModel.Localizable(true)]
    public string Header
    {
        get;
        set => SetLayout(ref field, value ?? string.Empty);
    } = string.Empty;

    /// <summary>Gets or sets the name of an icon in the window's icon sets, shown before the header.</summary>
    public string IconName
    {
        get;
        set => SetLayout(ref field, value ?? string.Empty);
    } = string.Empty;

    /// <summary>
    /// Gets or sets a value indicating whether the tab shows its header. A tab with only an icon keeps its header as its tool tip and
    /// the name screen readers speak. The header always shows when the tab has no icon.
    /// </summary>
    public bool ShowText
    {
        get;
        set => SetLayout(ref field, value);
    } = true;

    /// <summary>Gets or sets a value indicating whether the page's tab has a close button, which asks the tab view to close it.</summary>
    public bool IsClosable
    {
        get;
        set => SetLayout(ref field, value);
    }
}
