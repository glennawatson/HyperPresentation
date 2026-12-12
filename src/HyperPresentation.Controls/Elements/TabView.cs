// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;
using HyperPresentation.Controls.Declarative;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.Controls.Elements;

/// <summary>
/// Pages of controls of which one shows at a time, chosen from a strip of tabs. Add <see cref="TabPage"/> children; other children
/// are ignored. Every page is measured, so the view keeps one size whichever page is open, but only the open page is laid out
/// and drawn.
/// </summary>
[GeneratedElement(ElementShape.Children, Orientation.Vertical)]
[DebuggerDisplay("TabView {Name}: {Children.Count} pages")]
public sealed partial class TabView
{
    /// <summary>Signals each page the user opens.</summary>
    private readonly Signal<int> _selectionChanged = new();

    /// <summary>Signals each page the user asks to close.</summary>
    private readonly Signal<TabPage> _closeRequested = new();

    /// <summary>Signals a tab reorder the user proposes.</summary>
    private readonly Signal<TabReorderRequest> _reorderRequested = new();

    /// <summary>Signals a context request on a tab header, such as a right click.</summary>
    private readonly Signal<TabContextRequest> _contextRequested = new();

    /// <summary>The open page.</summary>
    private int _selectedIndex;

    /// <summary>Gets or sets the space reserved at the end of the tab strip, in device pixels.</summary>
    public double TabStripTrailingSpace
    {
        get;
        set => SetLayout(ref field, double.IsFinite(value) ? Math.Max(0, value) : 0);
    }

    /// <summary>Gets or sets whether dragging a tab requests a reorder without selecting it.</summary>
    public bool CanReorderTabs { get; set; }

    /// <summary>Gets or sets the open page. Setting it from code signals nothing.</summary>
    [UserChanges(nameof(SelectionChanged))]
    public int SelectedIndex
    {
        get => Math.Clamp(_selectedIndex, 0, Math.Max(0, Children.Count - 1));
        set => SetLayout(ref _selectedIndex, Math.Max(0, value));
    }

    /// <summary>Gets the open page, or <see langword="null"/> when there is none.</summary>
    public TabPage? SelectedPage => Children.Count > 0 ? Children[SelectedIndex] as TabPage : null;

    /// <summary>Gets the zero-based index of the tab header under the pointer, or -1 when none is hovered.</summary>
    public int HoveredIndex => HoverTab;

    /// <summary>Gets the pages the user opens, by their place.</summary>
    public IObservable<int> SelectionChanged => _selectionChanged;

    /// <summary>Gets the pages the user asks to close, by their close button, middle click or Delete on the strip. The app removes the page, or keeps it.</summary>
    public IObservable<TabPage> CloseRequested => _closeRequested;

    /// <summary>Gets the tab moves the user requests, without changing the order until the app accepts.</summary>
    public IObservable<TabReorderRequest> ReorderRequested => _reorderRequested;

    /// <summary>Gets context requests on tab headers, such as right clicks.</summary>
    public IObservable<TabContextRequest> ContextRequested => _contextRequested;

    /// <summary>Gets or sets the tab under the pointer, or -1.</summary>
    internal int HoverTab { get; set; } = -1;

    /// <summary>Gets or sets how far the tab strip has scrolled.</summary>
    internal double StripOffset { get; set; }

    /// <summary>Gets or sets the tab press captured by the pointer.</summary>
    internal TabDrag? Drag { get; set; }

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

    /// <summary>Moves a page to an index without selecting it or raising a user request.</summary>
    /// <param name="page">The page to move.</param>
    /// <param name="index">Its index after the move.</param>
    /// <returns>Whether the page moved.</returns>
    public bool MoveTab(TabPage page, int index)
    {
        ArgumentNullException.ThrowIfNull(page);
        var from = TabStrip.IndexOf(this, page);
        if (from < 0 || index < 0 || index >= Children.Count || from == index)
        {
            return false;
        }

        var selected = SelectedIndex;
        _selectedIndex = from == selected ? index : selected + ShiftSelection(selected, from, index);
        Panels.MoveChild(this, page, index);
        return true;
    }

    /// <summary>Reports a tab drop without assuming it will be accepted.</summary>
    /// <param name="page">The page dragged.</param>
    /// <param name="from">The page's current index.</param>
    /// <param name="to">The proposed final index.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal void RequestReorder(TabPage page, int from, int to) => _reorderRequested.OnNext(new(page, from, to));

    /// <summary>Reports a context action on a tab header.</summary>
    /// <param name="page">The tab's page.</param>
    /// <param name="index">The tab's index.</param>
    /// <param name="x">The pointer's x coordinate.</param>
    /// <param name="y">The pointer's y coordinate.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal void RequestContext(TabPage page, int index, double x, double y) => _contextRequested.OnNext(new(page, index, x, y));

    /// <summary>Gets the index shift when another page moves across the selected one.</summary>
    /// <param name="selected">The selected index.</param>
    /// <param name="from">The moved page's previous index.</param>
    /// <param name="to">The moved page's new index.</param>
    /// <returns>The shift to keep the selected page open.</returns>
    private static int ShiftSelection(int selected, int from, int to)
    {
        if (from < selected && to >= selected)
        {
            return -1;
        }

        return from > selected && to <= selected ? 1 : 0;
    }

    /// <summary>Completes the element's change signals once it is disposed.</summary>
    private void Release()
    {
        _selectionChanged.OnCompleted();
        _selectionChanged.Dispose();
        _closeRequested.OnCompleted();
        _closeRequested.Dispose();
        _reorderRequested.OnCompleted();
        _reorderRequested.Dispose();
        _contextRequested.OnCompleted();
        _contextRequested.Dispose();
    }
}
