// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Controls.Declarative;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.Controls.Elements;

/// <summary>
/// A paragraph that wraps to its width, with <c>**strong**</c> text, <c>`code`</c> in the fixed-width face and <c>[links](target)</c>;
/// a backslash shows the next character as it is. A click, or Enter or Space on the link the keyboard is on, signals the link's target
/// through <see cref="LinkActivated"/>. Tab visits each link before it leaves the paragraph.
/// </summary>
[GeneratedElement(ElementShape.Plain)]
[DebuggerDisplay("RichLabel {Name}: {Text}")]
public sealed partial class RichLabel
{
    /// <summary>Signals the target of each link the user opens.</summary>
    private readonly Signal<string> _linkActivated = new();

    /// <summary>Gets or sets the marked text.</summary>
    [DisplayText]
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

    /// <summary>Gets the text without its marks, as a reader speaks it.</summary>
    public string PlainText { get; private set; } = string.Empty;

    /// <summary>Gets the links in the text.</summary>
    public int LinkCount { get; private set; }

    /// <summary>Gets the targets of the links the user opens.</summary>
    public IObservable<string> LinkActivated => _linkActivated;

    /// <summary>Gets the text's runs, each shown one way.</summary>
    internal RichRun[] Runs { get; private set; } = [];

    /// <summary>Gets the words placed on lines for the last width asked for.</summary>
    internal RichLines Lines { get; } = new();

    /// <summary>Gets or sets the run of the link under the pointer, or -1.</summary>
    internal int HoverLink { get; set; } = -1;

    /// <summary>Gets or sets the run of the link the keyboard is on, or -1.</summary>
    internal int FocusLink { get; set; } = -1;

    /// <summary>Signals a link's target when the paragraph can be used.</summary>
    /// <param name="run">The link's run.</param>
    internal void Open(int run)
    {
        if (IsEnabled && run >= 0 && run < Runs.Length && Runs[run].Kind == RichRunKind.Link)
        {
            _linkActivated.OnNext(Runs[run].Target);
        }
    }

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
    private void Release()
    {
        _linkActivated.OnCompleted();
        _linkActivated.Dispose();
    }
}
