// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.Controls.Tests.Layouts;

/// <summary>The view model the settings layout binds to: observables for what changes, a plain property read once, and a method.</summary>
public sealed class SettingsViewModel : IDisposable
{
    /// <summary>The text size the slider starts at.</summary>
    private const double StartSize = 12;

    /// <summary>Gets the dark mode switch, which the layout binds both ways.</summary>
    public Signal<bool> DarkMode { get; } = new();

    /// <summary>Gets whether saving is allowed.</summary>
    public Signal<bool> CanSave { get; } = new();

    /// <summary>Gets whether work is under way, which disables the cancel button.</summary>
    public Signal<bool> Busy { get; } = new();

    /// <summary>Gets the edits the user makes to their name.</summary>
    public Signal<string> NameEdits { get; } = new();

    /// <summary>Gets or sets the heading, read once.</summary>
    public string Title { get; set; } = "Settings";

    /// <summary>Gets or sets the text size, a plain property bound both ways.</summary>
    public double TextSize { get; set; } = StartSize;

    /// <summary>Gets the number of times Save ran.</summary>
    public int Saves { get; private set; }

    /// <summary>Counts a save.</summary>
    public void Save() => Saves++;

    /// <inheritdoc/>
    public void Dispose()
    {
        DarkMode.Dispose();
        CanSave.Dispose();
        Busy.Dispose();
        NameEdits.Dispose();
    }
}
