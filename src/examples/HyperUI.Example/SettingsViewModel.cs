// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;
using ReactiveUI.Primitives.Signals;

namespace HyperUI.Example;

/// <summary>The settings the example window edits: observables the window follows, and actions its buttons call.</summary>
[DebuggerDisplay("SettingsViewModel")]
public sealed class SettingsViewModel : IDisposable
{
    /// <summary>The text size the window starts at, in points.</summary>
    private const double StartSize = 11;

    /// <summary>Initializes a new instance of the <see cref="SettingsViewModel"/> class.</summary>
    public SettingsViewModel() => TextSize.OnNext(StartSize);

    /// <summary>Gets the dark colours switch.</summary>
    public Signal<bool> DarkMode { get; } = new();

    /// <summary>Gets the reduce motion switch.</summary>
    public Signal<bool> ReduceMotion { get; } = new();

    /// <summary>Gets whether anything changed since the last save.</summary>
    public Signal<bool> HasChanges { get; } = new();

    /// <summary>Gets the interface text size in points.</summary>
    public ReplaySignal<double> TextSize { get; } = new(1);

    /// <summary>Gets a signal that the window should close.</summary>
    public Signal<bool> Closing { get; } = new();

    /// <summary>Notes that the name changed.</summary>
    /// <param name="name">The new name.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void NameChanged(string name) => HasChanges.OnNext(!string.IsNullOrWhiteSpace(name));

    /// <summary>Saves the settings and closes.</summary>
    public void Save()
    {
        HasChanges.OnNext(false);
        Closing.OnNext(true);
    }

    /// <summary>Closes without saving.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Cancel() => Closing.OnNext(true);

    /// <inheritdoc/>
    public void Dispose()
    {
        DarkMode.Dispose();
        ReduceMotion.Dispose();
        HasChanges.Dispose();
        TextSize.Dispose();
        Closing.Dispose();
    }
}
