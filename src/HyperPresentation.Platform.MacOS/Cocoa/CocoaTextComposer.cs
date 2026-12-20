// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.ExceptionServices;
using System.Runtime.Versioning;
using HyperPresentation.Core.Input;
using HyperPresentation.Rendering.Metal.ObjectiveC;
using HyperPresentation.Windowing.Windows;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.Platform.MacOS.Cocoa;

/// <summary>The state behind a window's <c>NSTextInputClient</c>: the marked text, the committed text and where the text cursor is.</summary>
/// <param name="typed">Receives each character of the committed text.</param>
/// <param name="selected">Told of the text the input method is about to replace.</param>
/// <remarks>
/// Source: the <c>NSTextInputClient</c> protocol of AppKit. The window shows the marked text itself from <see cref="Compositions"/>.
/// </remarks>
[DebuggerDisplay("CocoaTextComposer: {MarkedLength}")]
[SupportedOSPlatform("macos26.0")]
public sealed class CocoaTextComposer(IObserver<TypedCharacter> typed, IObserver<SurroundingSelection> selected) : IDisposable
{
    /// <summary>Carries the marked text.</summary>
    private readonly Signal<TextComposition> _compositions = new();

    /// <summary>The part of the marked text the input method has selected.</summary>
    private MarkedSelection _markedSelection;

    /// <summary>A failure raised inside a call from AppKit, thrown once AppKit has returned.</summary>
    private ExceptionDispatchInfo? _failure;

    /// <summary>Gets the text being built. A composition with empty text means it ended.</summary>
    public IObservable<TextComposition> Compositions => _compositions;

    /// <summary>Gets the length of the marked text in UTF-16 code units, 0 when none is marked.</summary>
    public int MarkedLength { get; private set; }

    /// <summary>Gets a value indicating whether any text is marked.</summary>
    public bool HasMarkedText => MarkedLength > 0;

    /// <summary>Gets the range of the marked text.</summary>
    public CocoaRange MarkedRange => HasMarkedText ? new((ulong)SelectionStart, (ulong)MarkedLength) : CocoaRange.None;

    /// <summary>
    /// Gets what <c>selectedRange</c> answers: the selection in the control's text, or within the marked text while there is some;
    /// the start when the control's text is not told.
    /// </summary>
    public CocoaRange SelectedRange
    {
        get
        {
            if (Control.SurroundingText is null)
            {
                return default;
            }

            return HasMarkedText
                ? new((ulong)(SelectionStart + _markedSelection.Start), (ulong)(_markedSelection.End - _markedSelection.Start))
                : new((ulong)SelectionStart, (ulong)Math.Abs(Control.SurroundingCursor - Control.SurroundingAnchor));
        }
    }

    /// <summary>Gets or sets the focused control, whose text the input method may read; a default value for none.</summary>
    public TextInputState Control { get; set; }

    /// <summary>Gets or sets the text cursor's rectangle in screen points, which the candidate window is placed beside.</summary>
    public CoreGraphicsRect ScreenArea { get; set; }

    /// <summary>Gets or sets the modifier keys of the key being handled.</summary>
    public KeyModifiers Modifiers { get; set; }

    /// <summary>Gets or sets what makes the strings the text client gives AppKit.</summary>
    internal IObjectiveCHolds? Holds { get; set; }

    /// <summary>Gets where the selection starts in the control's text; 0 when it is not told.</summary>
    private int SelectionStart => Control.SurroundingText is null ? 0 : Math.Min(Control.SurroundingCursor, Control.SurroundingAnchor);

    /// <summary>Commits text: ends the marked text and types it.</summary>
    /// <param name="text">The text.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Insert(string text) => Insert(text, CocoaRange.None);

    /// <summary>Takes text the input method settled on, in place of a range of the control's text.</summary>
    /// <param name="text">The text.</param>
    /// <param name="replacement">The range it replaces; <see cref="CocoaRange.None"/> for the selection.</param>
    public void Insert(string text, CocoaRange replacement)
    {
        Replace(replacement);
        Unmark();
        CocoaText.Report(text, Modifiers, typed);
    }

    /// <summary>Replaces the marked text.</summary>
    /// <param name="text">The text, empty to end it.</param>
    /// <param name="selected">The selection inside the text, which is where the cursor is.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Mark(string text, CocoaRange selected) => Mark(text, selected, CocoaRange.None);

    /// <summary>Takes the text the input method is composing, over a range of the control's text, as reconversion does.</summary>
    /// <param name="text">The composition; empty removes it.</param>
    /// <param name="selected">The part of it the input method has selected, in UTF-16 characters.</param>
    /// <param name="replacement">The range it is composed over; <see cref="CocoaRange.None"/> for the selection.</param>
    public void Mark(string text, CocoaRange selected, CocoaRange replacement)
    {
        ArgumentNullException.ThrowIfNull(text);
        Replace(replacement);
        if (text.Length == 0)
        {
            Unmark();
            return;
        }

        var start = (int)Math.Min(selected.Location, (ulong)text.Length);
        var end = (int)Math.Min((ulong)(text.Length - start), selected.Length) + start;
        MarkedLength = text.Length;
        _markedSelection = new(start, end);
        _compositions.OnNext(new(text, start, end));
    }

    /// <summary>Ends the marked text, when there is some.</summary>
    public void Unmark()
    {
        if (!HasMarkedText)
        {
            return;
        }

        MarkedLength = 0;
        _compositions.OnNext(new(string.Empty, -1, -1));
    }

    /// <summary>Takes a part of the control's text, as <c>attributedSubstringForProposedRange:actualRange:</c> does.</summary>
    /// <param name="proposed">The range asked for, which may reach outside the text.</param>
    /// <param name="actual">The range given.</param>
    /// <returns>The text, or <see langword="null"/> when there is none there.</returns>
    public string? Substring(CocoaRange proposed, out CocoaRange actual)
    {
        actual = CocoaRange.None;
        if (Control.SurroundingText is not { } text || proposed.Location > (ulong)text.Length)
        {
            return null;
        }

        var start = (int)proposed.Location;
        var length = (int)Math.Min(proposed.Length, (ulong)(text.Length - start));
        actual = new((ulong)start, (ulong)length);
        return text[start..(start + length)];
    }

    /// <summary>Keeps a failure raised inside a call from AppKit, which no exception can leave.</summary>
    /// <param name="failure">The failure.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Fail(Exception failure) => _failure = ExceptionDispatchInfo.Capture(failure);

    /// <summary>Throws the failure kept, if there is one.</summary>
    public void ThrowKeptFailure()
    {
        var failure = _failure;
        _failure = null;
        failure?.Throw();
    }

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Dispose() => _compositions.Dispose();

    /// <summary>Selects the range of the control's text the input method is about to replace.</summary>
    /// <param name="range">The range; one outside the text, or given while text is marked, is left alone.</param>
    private void Replace(CocoaRange range)
    {
        if (HasMarkedText || Control.SurroundingText is not { } text || range.Location > (ulong)text.Length || range.Length > (ulong)text.Length - range.Location)
        {
            return;
        }

        var start = (int)range.Location;
        var end = start + (int)range.Length;
        Control = Control with { SurroundingCursor = end, SurroundingAnchor = start };
        selected.OnNext(new(start, end));
    }

    /// <summary>The part of the marked text the input method has selected.</summary>
    /// <param name="Start">Where it starts.</param>
    /// <param name="End">Where it ends.</param>
    private readonly record struct MarkedSelection(int Start, int End);
}
