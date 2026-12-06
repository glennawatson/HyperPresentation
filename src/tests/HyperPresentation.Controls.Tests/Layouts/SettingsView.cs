// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;

namespace HyperPresentation.Controls.Tests.Layouts;

/// <summary>The hand-written half of the settings view: the generator writes the other half from SettingsView.ui.json.</summary>
public sealed partial class SettingsView : IDisposable
{
    /// <summary>Gets the number of times the tree was built.</summary>
    public int Builds { get; private set; }

    /// <inheritdoc/>
    public void Dispose() => Content.Dispose();

    /// <summary>Counts builds, to show the tree is built once, and finishes a named element in code.</summary>
    /// <param name="content">The top element.</param>
    private partial void OnBuilt(Column content)
    {
        Builds++;
        DarkMode.ToolTip = "Follows the desktop";
    }
}
