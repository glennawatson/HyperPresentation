// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.ComponentModel.DataAnnotations;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using HyperPresentation.Controls.Blocks;
using HyperPresentation.Shared;
using HyperPresentation.Text;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.Controls.Elements;

/// <summary>
/// A paragraph that wraps to its width, with <c>**strong**</c> text, <c>`code`</c> in the fixed-width face and <c>[links](target)</c>;
/// a backslash shows the next character as it is. A click, or Enter or Space on the link the keyboard is on, signals the link's target
/// through <see cref="LinkActivated"/>. Tab visits each link before it leaves the paragraph.
/// </summary>
[DebuggerDisplay("RichLabel {Name}: {Text}")]
public sealed partial class RichLabel : IGenerated
{
    /// <summary>The line spacing of a label that asks for none: each line takes the height of its text.</summary>
    private const double SingleSpacing = 1;

    /// <summary>Signals the target of each link the user opens.</summary>
    private readonly Signal<string> _linkActivated = new();

    /// <summary>How the text is set; by default the window's own text with each line as tall as its text.</summary>
    private TextTypography _typography = TextTypography.Default with { LineSpacing = SingleSpacing, ParagraphSpacing = 0 };

    /// <summary>Gets or sets the marked text.</summary>
    [System.ComponentModel.Localizable(true)]
    public string Text
    {
        get;
        set
        {
            var text = value ?? string.Empty;
            if (SetLayout(ref field, text))
            {
                Read(text);
            }
        }
    } = string.Empty;

    /// <summary>Gets or sets the kind of face the text is set in; strong text is bold in it and code stays fixed-width.</summary>
    public TextFamily FontFamily
    {
        get => Typography.Family;
        set => SetLayout(ref _typography, Typography with { Family = value });
    }

    /// <summary>Gets or sets the text size, in the unit of the window's body text; 0 uses the window's own size.</summary>
    [Range(0.0, double.PositiveInfinity)]
    public double FontSize
    {
        get => Typography.Size;
        set => SetLayout(ref _typography, Typography.WithSize(value));
    }

    /// <summary>Gets or sets the distance from one line to the next as a multiple of the text's own line height; below 1 is taken as 1.</summary>
    [Range(1.0, double.PositiveInfinity)]
    public double LineSpacing
    {
        get => Typography.LineSpacing;
        set => SetLayout(ref _typography, Typography.WithLineSpacing(value, SingleSpacing));
    }

    /// <summary>Gets or sets the most characters a line may hold, which keeps lines easy to follow on a wide window; 0 for the whole width.</summary>
    [Range(0, int.MaxValue)]
    public int MaxLineChars
    {
        get => Typography.MaxLineChars;
        set => SetLayout(ref _typography, Typography.WithMaxLineChars(value));
    }

    /// <summary>Gets or sets the background colour as 0xAARRGGBB drawn behind the text, or 0 for none.</summary>
    public uint Paper
    {
        get => Typography.Paper;
        set => SetPaint(ref _typography, Typography with { Paper = value });
    }

    /// <summary>Gets or sets the colour of text that is not a link as 0xAARRGGBB, or 0 for the window's own.</summary>
    public uint Ink
    {
        get => Typography.Ink;
        set => SetPaint(ref _typography, Typography with { Ink = value });
    }

    /// <summary>
    /// Gets or sets the runs of characters drawn with a highlight behind them, such as search matches. Characters are counted in the
    /// <see cref="PlainText"/> and a label has one block, number 0, so a run with another block is ignored.
    /// </summary>
    public IReadOnlyList<TextHighlight> Highlights
    {
        get;
        set
        {
            var highlights = value ?? [];
            SortedHighlights = BlockHighlights.Sorted(highlights);
            Invalidate(false);
            _ = SetValue(ref field, highlights);
        }
    } = [];

    /// <summary>Gets the text without its marks, as a reader speaks it.</summary>
    public string PlainText { get; private set; } = string.Empty;

    /// <summary>Gets the links in the text.</summary>
    public int LinkCount { get; private set; }

    /// <summary>Gets the targets of the links the user opens.</summary>
    public IObservable<string> LinkActivated => _linkActivated;

    /// <summary>Gets the text's runs, each shown one way.</summary>
    public RichRun[] Runs { get; private set; } = [];

    /// <summary>Gets the words placed on lines for the last width asked for.</summary>
    public RichLines Lines { get; } = new();

    /// <summary>Gets how the text is set.</summary>
    public TextTypography Typography => _typography;

    /// <summary>Gets the highlights that apply to the label, sorted by start.</summary>
    public TextHighlight[] SortedHighlights { get; private set; } = [];

    /// <summary>Gets or sets the run of the link under the pointer, or -1; a number that is no run is taken as -1.</summary>
    [System.ComponentModel.Browsable(false)]
    public int HoverLink
    {
        get;
        set => field = RunOrNone(value);
    } = -1;

    /// <summary>Gets or sets the run of the link the keyboard is on, or -1; a number that is no run is taken as -1.</summary>
    [System.ComponentModel.Browsable(false)]
    public int FocusLink
    {
        get;
        set => field = RunOrNone(value);
    } = -1;

    /// <summary>Signals a link's target when the paragraph can be used.</summary>
    /// <param name="run">The link's run.</param>
    public void Open(int run)
    {
        if (IsEnabled && run >= 0 && run < Runs.Length && Runs[run].Kind == RichRunKind.Link)
        {
            _linkActivated.OnNext(Runs[run].Target);
        }
    }

    /// <summary>Keeps a run number that names a run, and takes any other as none.</summary>
    /// <param name="run">The run number.</param>
    /// <returns>The run number, or -1.</returns>
    private int RunOrNone(int run) => (uint)run < (uint)Runs.Length ? run : -1;

    /// <summary>Reads new marked text into runs, and lets go of the lit link and the link the keyboard was on.</summary>
    /// <param name="text">The marked text.</param>
    private void Read(string text)
    {
        Runs = RichMarkup.Parse(text);
        PlainText = RichMarkup.PlainOf(Runs);
        LinkCount = 0;
        for (var i = 0; i < Runs.Length; i++)
        {
            LinkCount += Runs[i].Kind == RichRunKind.Link ? 1 : 0;
        }

        HoverLink = -1;
        FocusLink = -1;
    }

    /// <summary>Completes the element's signals once it is disposed.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private void Release() => _linkActivated.CompleteAndDispose();
}
