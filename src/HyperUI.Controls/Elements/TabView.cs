// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperUI.Controls.Declarative;
using ReactiveUI.Primitives.Signals;

namespace HyperUI.Controls.Elements;

/// <summary>
/// Pages of controls of which one shows at a time, chosen from a strip of tabs. Add <see cref="TabPage"/> children; other children
/// are ignored. Every page is measured, so the view keeps one size whichever page is open, but only the open page is laid out
/// and drawn.
/// </summary>
[DebuggerDisplay("TabView {Name}: {Children.Count} pages")]
public sealed class TabView : Panel
{
    /// <summary>Signals each page the user opens.</summary>
    private readonly Signal<int> _selectionChanged = new();

    /// <summary>Signals each page the user asks to close.</summary>
    private readonly Signal<TabPage> _closeRequested = new();

    /// <summary>The open page.</summary>
    private int _selectedIndex;

    /// <summary>Initializes a new instance of the <see cref="TabView"/> class.</summary>
    public TabView()
        : base(Orientation.Vertical)
    {
    }

    /// <summary>Gets or sets the open page. Setting it from code signals nothing.</summary>
    [UserChanges(nameof(SelectionChanged))]
    public int SelectedIndex
    {
        get => Math.Clamp(_selectedIndex, 0, Math.Max(0, Children.Count - 1));
        set => SetLayout(ref _selectedIndex, Math.Max(0, value));
    }

    /// <summary>Gets the open page, or <see langword="null"/> when there is none.</summary>
    public TabPage? SelectedPage => Children.Count > 0 ? Children[SelectedIndex] as TabPage : null;

    /// <summary>Gets the pages the user opens, by their place.</summary>
    public IObservable<int> SelectionChanged => _selectionChanged;

    /// <summary>Gets the pages the user asks to close, by their close button or Delete on the strip. The app removes the page, or keeps it.</summary>
    public IObservable<TabPage> CloseRequested => _closeRequested;

    /// <summary>Gets or sets the tab under the pointer, or -1.</summary>
    internal int HoverTab { get; set; } = -1;

    /// <summary>Opens a page as the user would, signalling the change.</summary>
    /// <param name="index">The page.</param>
    public void Choose(int index)
    {
        if (!IsEnabled || index < 0 || index >= Children.Count || !SetLayout(ref _selectedIndex, index))
        {
            return;
        }

        _selectionChanged.OnNext(index);
    }

    /// <summary>Asks to close a closable page as the user would, and signals.</summary>
    /// <param name="index">The page.</param>
    public void RequestClose(int index)
    {
        if (IsEnabled && index >= 0 && index < Children.Count && Children[index] is TabPage { IsClosable: true } page)
        {
            _closeRequested.OnNext(page);
        }
    }

    /// <inheritdoc/>
    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (!disposing)
        {
            return;
        }

        _selectionChanged.OnCompleted();
        _selectionChanged.Dispose();
        _closeRequested.OnCompleted();
        _closeRequested.Dispose();
    }
}
