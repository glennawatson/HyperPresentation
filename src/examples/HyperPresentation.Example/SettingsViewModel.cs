// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Globalization;
using System.Runtime.CompilerServices;
using HyperPresentation.Controls.Elements;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.Example;

/// <summary>The settings the window edits, as observables the view binds to, and the actions its controls call.</summary>
[DebuggerDisplay("SettingsViewModel")]
public sealed class SettingsViewModel : IDisposable
{
    /// <summary>The text size the window opens with.</summary>
    private const double StartSize = 11;

    /// <summary>The smallest text size.</summary>
    private const double SmallestSize = 8;

    /// <summary>The largest text size.</summary>
    private const double LargestSize = 20;

    /// <summary>The text size now.</summary>
    private double _size = StartSize;

    /// <summary>Initializes a new instance of the <see cref="SettingsViewModel"/> class.</summary>
    public SettingsViewModel()
    {
        TextSize.OnNext(StartSize);
        Status.OnNext("Ready");
        Busy.OnNext(false);
    }

    /// <summary>Gets whether the dark colours are on.</summary>
    public Signal<bool> DarkMode { get; } = new();

    /// <summary>Gets whether moving pictures hold still.</summary>
    public Signal<bool> ReduceMotion { get; } = new();

    /// <summary>Gets whether focus mode is on.</summary>
    public Signal<bool> FocusMode { get; } = new();

    /// <summary>Gets whether there is anything to save.</summary>
    public Signal<bool> HasChanges { get; } = new();

    /// <summary>Gets the text size in points.</summary>
    public ReplaySignal<double> TextSize { get; } = new(1);

    /// <summary>Gets the line the status bar shows.</summary>
    public ReplaySignal<string> Status { get; } = new(1);

    /// <summary>Gets whether work is under way.</summary>
    public ReplaySignal<bool> Busy { get; } = new(1);

    /// <summary>Gets the requests to close the window.</summary>
    public Signal<bool> Closing { get; } = new();

    /// <summary>Makes the text a point larger.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Larger() => Resize(_size + 1);

    /// <summary>Makes the text a point smaller.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Smaller() => Resize(_size - 1);

    /// <summary>Notes a search.</summary>
    /// <param name="text">What is searched for.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Search(string text) => Status.OnNext(string.IsNullOrEmpty(text) ? "Ready" : $"Searching for \"{text}\"");

    /// <summary>Notes the spacing chosen.</summary>
    /// <param name="index">The choice.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void SpacingChosen(int index) => Changed($"Spacing {index + 1} of 3");

    /// <summary>Notes the highlight chosen.</summary>
    /// <param name="argb">The colour.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void HighlightChosen(uint argb) => Changed($"Highlight #{argb & 0x00FFFFFF:X6}");

    /// <summary>Opens a library item.</summary>
    /// <param name="item">The item.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void OpenItem(TreeNode item) => Status.OnNext($"Opened {item?.Text}");

    /// <summary>Notes the order the table was asked for.</summary>
    /// <param name="sort">The order.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Sort(TableSort sort) => Status.OnNext($"Sorted by column {sort.Column + 1}{(sort.Descending ? ", largest first" : string.Empty)}");

    /// <summary>Notes a change to the notes.</summary>
    /// <param name="text">The notes.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void NotesChanged(string text) => Changed($"{text?.Length ?? 0} characters of notes");

    /// <summary>Notes the review day chosen.</summary>
    /// <param name="day">The day.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void ReviewChosen(DateOnly day) => Changed($"Review on {day.ToString("D", CultureInfo.CurrentCulture)}");

    /// <summary>Shows what the settings are for.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void About() => Status.OnNext("These settings make long reading calmer.");

    /// <summary>Saves and closes.</summary>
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
        FocusMode.Dispose();
        HasChanges.Dispose();
        TextSize.Dispose();
        Status.Dispose();
        Busy.Dispose();
        Closing.Dispose();
    }

    /// <summary>Sets the text size within its range.</summary>
    /// <param name="points">The size.</param>
    private void Resize(double points)
    {
        _size = Math.Clamp(points, SmallestSize, LargestSize);
        TextSize.OnNext(_size);
    }

    /// <summary>Notes a change that can be saved.</summary>
    /// <param name="what">What changed.</param>
    private void Changed(string what)
    {
        Status.OnNext(what);
        HasChanges.OnNext(true);
    }
}
