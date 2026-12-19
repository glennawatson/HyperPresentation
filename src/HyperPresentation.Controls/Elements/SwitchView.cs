// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Elements;

/// <summary>
/// Shows the one child whose name is asked for, and takes no room when there is none. Bind <see cref="Shown"/> to what the person is
/// doing, and give each child the name of a task, to show the tool bar of that task and no other.
/// </summary>
[DebuggerDisplay("SwitchView {Name}: {Shown}")]
public sealed partial class SwitchView : IGenerated, IPanel
{
    /// <summary>Gets or sets the name of the child shown; empty, or a name no child has, shows nothing.</summary>
    public string Shown
    {
        get;
        set => SetLayout(ref field, value ?? string.Empty);
    } = string.Empty;

    /// <summary>Gets the child shown, or <see langword="null"/> for none.</summary>
    public IElement? ShownChild
    {
        get
        {
            var children = Children;
            for (var i = 0; i < children.Count; i++)
            {
                if (IsShown(children[i]))
                {
                    return children[i];
                }
            }

            return null;
        }
    }

    /// <summary>Gets whether a child has the name asked for.</summary>
    /// <param name="child">The child.</param>
    /// <returns><see langword="true"/> when it has, and is visible.</returns>
    private bool IsShown(IElement child) => Shown.Length > 0 && child.IsVisible && string.Equals(child.Name, Shown, StringComparison.Ordinal);
}
