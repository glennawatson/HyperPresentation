// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Core.Layout;

namespace HyperPresentation.Controls.Elements;

/// <summary>The tab header under the pointer, so an app can show a preview beside it.</summary>
/// <param name="Page">The tab's page, or <see langword="null"/> when the pointer is over no tab.</param>
/// <param name="Index">The tab's index, or -1 when the pointer is over no tab.</param>
/// <param name="Bounds">The visible part of the tab header, in window coordinates; empty when the pointer is over no tab.</param>
[DebuggerDisplay("TabHover {Index}")]
public readonly record struct TabHover(TabPage? Page, int Index, LayoutRect Bounds)
{
    /// <summary>Gets the value for a pointer over no tab.</summary>
    public static TabHover None { get; } = new(null, -1, default);
}
