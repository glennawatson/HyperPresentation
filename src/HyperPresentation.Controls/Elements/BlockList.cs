// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.ComponentModel.DataAnnotations;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using HyperPresentation.Controls.Blocks;
using HyperPresentation.Core.Accessibility;
using HyperPresentation.Text;

namespace HyperPresentation.Controls.Elements;

/// <summary>
/// A long run of text blocks, such as paragraphs and headings, shown for reading. Blocks have different heights and come from an
/// <see cref="IBlockSource"/> a group at a time as they near the screen, so a very long text is never loaded whole. The text is
/// set by its typography: face, size, line and paragraph spacing, line width and colours. One block is current: a click or the
/// arrow keys move it, Enter or a double click chooses it, and the others can fade. Highlights mark runs of characters, such as
/// search matches. It scrolls like any list and reads to screen readers as a list of headings and items. It fills its place like
/// a list does, so give it a grow share or a height; it holds only its own view, so add nothing to it.
/// </summary>
[DebuggerDisplay("BlockList {Name}: {Count} blocks")]
public sealed partial class BlockList : IGenerated, IComposedControl
{
    /// <summary>The blocks, their places and their state.</summary>
    private readonly BlockListContent _content;

    /// <summary>The highlights as set.</summary>
    private IReadOnlyList<TextHighlight> _highlights = [];

    /// <summary>Initializes a new instance of the <see cref="BlockList"/> class.</summary>
    public BlockList()
    {
        var pane = new Canvas { Grow = 1, Role = AccessibleRole.List };
        _content = new(pane);
        pane.Content = _content;
        pane.AccessibleContent = _content.Tree;
        Add(pane);
    }

    /// <summary>Gets or sets where the blocks come from; changing it starts the list again from its top.</summary>
    public IBlockSource? Source
    {
        get;
        set
        {
            if (ReferenceEquals(field, value))
            {
                return;
            }

            field = value;
            BlockListScroll.SetSource(_content, value);
            ElementState.RaisePropertyChanged(this, nameof(Source));
        }
    }

    /// <summary>Gets or sets what screen readers call the list, such as the open text's title.</summary>
    [System.ComponentModel.Localizable(true)]
    public string Label
    {
        get;
        set
        {
            _ = SetValue(ref field, value ?? string.Empty);
            _content.Pane.Label = field;
            _content.Tree.Label = field;
            _content.Version++;
            _content.Pane.Redraw();
        }
    } = string.Empty;

    /// <summary>Gets or sets the kind of face the text is set in.</summary>
    public TextFamily FontFamily
    {
        get => _content.Typography.Family;
        set => Typeset(_content.Typography with { Family = value });
    }

    /// <summary>Gets or sets the text size, in the unit of the window's body text; 0 uses the window's own size.</summary>
    [Range(0.0, double.PositiveInfinity)]
    public double FontSize
    {
        get => _content.Typography.Size;
        set => Typeset(_content.Typography.WithSize(value));
    }

    /// <summary>Gets or sets the distance from one line to the next as a multiple of the text's own line height; below 1 is taken as 1.</summary>
    [Range(1.0, double.PositiveInfinity)]
    public double LineSpacing
    {
        get => _content.Typography.LineSpacing;
        set => Typeset(_content.Typography.WithLineSpacing(value, TextTypography.DefaultLineSpacing));
    }

    /// <summary>Gets or sets the space after each block as a multiple of the line height; below 0 is taken as 0.</summary>
    [Range(0.0, double.PositiveInfinity)]
    public double ParagraphSpacing
    {
        get => _content.Typography.ParagraphSpacing;
        set => Typeset(_content.Typography.WithParagraphSpacing(value));
    }

    /// <summary>Gets or sets the most characters a line may hold, which keeps lines easy to follow on a wide window; 0 for the whole width.</summary>
    [Range(0, int.MaxValue)]
    public int MaxLineChars
    {
        get => _content.Typography.MaxLineChars;
        set => Typeset(_content.Typography.WithMaxLineChars(value));
    }

    /// <summary>Gets or sets the background colour as 0xAARRGGBB, or 0 for the window's own.</summary>
    public uint Paper
    {
        get => _content.Typography.Paper;
        set => Typeset(_content.Typography with { Paper = value });
    }

    /// <summary>Gets or sets the text colour as 0xAARRGGBB, or 0 for the window's own.</summary>
    public uint Ink
    {
        get => _content.Typography.Ink;
        set => Typeset(_content.Typography with { Ink = value });
    }

    /// <summary>Gets or sets how far the blocks other than the current one fade, from 0 for not at all to 1 for the paper's colour.</summary>
    [Range(0.0, 1.0)]
    public double Dimming
    {
        get => _content.Dimming;
        set
        {
            ElementChanges.Value(this, _content.Dimming, double.IsFinite(value) ? Math.Clamp(value, 0, 1) : 0, static (e, v) => e._content.Dimming = v);
            _content.Pane.Redraw();
        }
    }

    /// <summary>Gets or sets the runs of characters drawn with a highlight behind them, such as search matches. A run that covers nothing is ignored.</summary>
    public IReadOnlyList<TextHighlight> Highlights
    {
        get => _highlights;
        set
        {
            var highlights = value ?? [];
            _content.SetHighlights(highlights);
            _content.Pane.Redraw();
            _ = SetValue(ref _highlights, highlights);
        }
    }

    /// <summary>Gets or sets the colour behind <see cref="Highlights"/> as 0xAARRGGBB, or 0 for the theme's.</summary>
    public uint HighlightColor
    {
        get => _content.HighlightColor;
        set
        {
            ElementChanges.Value(this, _content.HighlightColor, value, static (e, v) => e._content.HighlightColor = v);
            _content.Pane.Redraw();
        }
    }

    /// <summary>Gets or sets the sentence being read, drawn lightly under the highlights and the word, or <see langword="null"/>.</summary>
    public TextHighlight? SentenceHighlight
    {
        get => _content.SentenceHighlight;
        set
        {
            ElementChanges.Value(this, _content.SentenceHighlight, value, static (e, v) => e._content.SentenceHighlight = v);
            _content.Pane.Redraw();
        }
    }

    /// <summary>Gets or sets the colour behind <see cref="SentenceHighlight"/> as 0xAARRGGBB, or 0 for the theme's.</summary>
    public uint SentenceHighlightColor
    {
        get => _content.SentenceHighlightColor;
        set
        {
            ElementChanges.Value(this, _content.SentenceHighlightColor, value, static (e, v) => e._content.SentenceHighlightColor = v);
            _content.Pane.Redraw();
        }
    }

    /// <summary>Gets or sets the word being read, drawn strongly over the sentence, or <see langword="null"/>.</summary>
    public TextHighlight? WordHighlight
    {
        get => _content.WordHighlight;
        set
        {
            ElementChanges.Value(this, _content.WordHighlight, value, static (e, v) => e._content.WordHighlight = v);
            _content.Pane.Redraw();
        }
    }

    /// <summary>Gets or sets the colour behind <see cref="WordHighlight"/> as 0xAARRGGBB, or 0 for the theme's.</summary>
    public uint WordHighlightColor
    {
        get => _content.WordHighlightColor;
        set
        {
            ElementChanges.Value(this, _content.WordHighlightColor, value, static (e, v) => e._content.WordHighlightColor = v);
            _content.Pane.Redraw();
        }
    }

    /// <summary>Gets or sets the current block, or -1 for none. Setting it from code scrolls it into view and signals nothing.</summary>
    [Range(-1, int.MaxValue)]
    public int Current
    {
        get => _content.Current;
        set
        {
            BlockListScroll.Update(_content);
            var index = Math.Clamp(value, -1, _content.Store.Count - 1);
            if (_content.Current == index)
            {
                return;
            }

            _content.Current = index;
            _content.Version++;
            BlockListScroll.Reveal(_content, index);
        }
    }

    /// <summary>Gets or sets the block at the top of the view. Setting it from code scrolls it to the top and signals nothing.</summary>
    public int FirstVisible
    {
        get => _content.Anchor;
        set => BlockListScroll.ScrollTo(_content, value);
    }

    /// <summary>Gets the number of blocks, as the source gave it when it was set or last reported a change.</summary>
    public int Count
    {
        get
        {
            BlockListScroll.Update(_content);
            return _content.Store.Count;
        }
    }

    /// <summary>Gets the blocks the user makes current.</summary>
    public IObservable<int> CurrentChanged => _content.CurrentChanged;

    /// <summary>Gets the first visible block each time the user scrolls it into a new place.</summary>
    public IObservable<int> FirstVisibleChanged => _content.FirstVisibleChanged;

    /// <summary>Gets the blocks the user chooses with Enter or a double click.</summary>
    public IObservable<int> Chosen => _content.Chosen;

    /// <summary>Puts a block at the top of the view, as setting <see cref="FirstVisible"/> does.</summary>
    /// <param name="index">The block; one out of range is brought into range.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void ScrollToItem(int index) => BlockListScroll.ScrollTo(_content, index);

    /// <summary>
    /// Scrolls by a number of screens, as Space and Page Down do in a reader: one is the height of the view, so a block a screen
    /// down comes to the top. It stops at the first and last block, and it is signalled like the user's own scroll.
    /// </summary>
    /// <param name="screens">How many screens; negative to go back, or a fraction for less than a screen.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void ScrollByScreens(double screens) => BlockListScroll.ScrollByScreens(_content, screens);

    /// <summary>Sets the typography and asks for a frame when it changed.</summary>
    /// <param name="typography">The new typography.</param>
    /// <param name="propertyName">The name of the setting that changed, which the compiler fills in inside its setter.</param>
    private void Typeset(in TextTypography typography, [CallerMemberName] string propertyName = "")
    {
        if (_content.Typography == typography)
        {
            return;
        }

        _content.Typography = typography;
        _content.Pane.Redraw();
        ElementState.RaisePropertyChanged(this, propertyName);
    }

    /// <summary>Stops loading and completes the element's change signals once it is disposed.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private void Release() => _content.Dispose();
}
