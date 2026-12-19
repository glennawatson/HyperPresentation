// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.ComponentModel.DataAnnotations;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.Controls.Elements;

/// <summary>
/// Pages of controls of which one shows at a time, chosen from a strip of tabs. Add <see cref="TabPage"/> children; other children
/// are ignored. Every page is measured, so the view keeps one size whichever page is open, but only the open page is laid out
/// and drawn. Its context menu opens on its tabs, after <see cref="ContextRequested"/> says which, and not inside a page.
/// </summary>
[DebuggerDisplay("TabView {Name}: {Children.Count} pages")]
public sealed partial class TabView : IGenerated, IPanel
{
    /// <summary>Signals each page the user opens.</summary>
    private readonly Signal<int> _selectionChanged = new();

    /// <summary>Signals each page the user asks to close.</summary>
    private readonly Signal<TabPage> _closeRequested = new();

    /// <summary>Signals that the user asks for another page.</summary>
    private readonly Signal<RxVoid> _addRequested = new();

    /// <summary>Signals a tab reorder the user proposes.</summary>
    private readonly Signal<TabReorderRequest> _reorderRequested = new();

    /// <summary>Signals a context request on a tab header, such as a right click.</summary>
    private readonly Signal<TabContextRequest> _contextRequested = new();

    /// <summary>Signals each change of the tab under the pointer.</summary>
    private readonly Signal<TabHover> _hoveredTabChanged = new();

    /// <summary>The open page.</summary>
    private int _selectedIndex;

    /// <summary>Gets or sets the space reserved at the end of the tab strip, in device pixels.</summary>
    public double TabStripTrailingSpace
    {
        get;
        set => SetLayout(ref field, double.IsFinite(value) ? Math.Max(0, value) : 0);
    }

    /// <summary>Gets or sets a value indicating whether the strip of tabs is shown; without it only the open page is, as in a presentation. The keys that change page still work.</summary>
    public bool ShowTabs
    {
        get;
        set => SetLayout(ref field, value);
    } = true;

    /// <summary>
    /// Gets or sets a value indicating whether a button after the last tab asks for another page. It is for the pointer, so offer the same
    /// action from a menu or a shortcut as well.
    /// </summary>
    public bool CanAddTabs
    {
        get;
        set => SetLayout(ref field, value);
    }

    /// <summary>Gets or sets whether dragging a tab requests a reorder without selecting it.</summary>
    public bool CanReorderTabs { get; set; }

    /// <summary>Gets or sets the open page. Setting it from code signals nothing.</summary>
    [Range(-1, int.MaxValue)]
    public int SelectedIndex
    {
        get => Math.Clamp(_selectedIndex, 0, Math.Max(0, Children.Count - 1));
        set => SetLayout(ref _selectedIndex, Math.Max(0, value));
    }

    /// <summary>Gets the open page, or <see langword="null"/> when there is none.</summary>
    public TabPage? SelectedPage => Children.Count > 0 ? Children[SelectedIndex] as TabPage : null;

    /// <summary>Gets the zero-based index of the tab header under the pointer, or -1 when none is hovered.</summary>
    public int HoveredIndex => HoverTab;

    /// <summary>Gets the tab header under the pointer with its bounds, or <see cref="TabHover.None"/>.</summary>
    public TabHover HoveredTab { get; private set; } = TabHover.None;

    /// <summary>
    /// Gets each change of <see cref="HoveredTab"/>: the pointer reaching or leaving a tab header, or a header moving under it. An app
    /// shows a preview from this; the keyboard opens a tab directly, so the preview needs to add nothing a tab's page does not show.
    /// </summary>
    public IObservable<TabHover> HoveredTabChanged => _hoveredTabChanged;

    /// <summary>Gets the pages the user opens, by their place.</summary>
    public IObservable<int> SelectedIndexChanged => _selectionChanged;

    /// <summary>Gets the pages the user asks to close, by their close button, middle click or Delete on the strip. The app removes the page, or keeps it.</summary>
    public IObservable<TabPage> CloseRequested => _closeRequested;

    /// <summary>Gets the times the user asks for another page with the button after the last tab. The app adds the page.</summary>
    public IObservable<RxVoid> AddRequested => _addRequested;

    /// <summary>Gets the tab moves the user requests, without changing the order until the app accepts.</summary>
    public IObservable<TabReorderRequest> ReorderRequested => _reorderRequested;

    /// <summary>Gets context requests on tab headers, such as right clicks.</summary>
    public IObservable<TabContextRequest> ContextRequested => _contextRequested;

    /// <summary>Gets or sets the tab under the pointer, or -1.</summary>
    [System.ComponentModel.Browsable(false)]
    public int HoverTab { get; set; } = -1;

    /// <summary>Gets or sets how far the tab strip has scrolled.</summary>
    [System.ComponentModel.Browsable(false)]
    public double StripOffset { get; set; }

    /// <summary>Gets or sets a value indicating whether the pointer is on the button after the last tab.</summary>
    /// <remarks>Internal: it is a fact of the pointer, which only input handling knows.</remarks>
    internal bool IsAddHovered { get; set; }

    /// <summary>Gets or sets the tab press captured by the pointer.</summary>
    /// <remarks>Internal: it holds one gesture of the pointer for a page of this view, so a value from outside would drag a page the view does not have.</remarks>
    internal TabDrag? Drag { get; set; }

    /// <summary>Gets or sets where across the window the pointer last was over the strip, to find the tab under it after a layout.</summary>
    /// <remarks>Internal: it is a fact of the pointer, which only input handling knows.</remarks>
    internal double HoverX { get; set; }

    /// <summary>Lights a tab as under the pointer and signals when what is under it changed.</summary>
    /// <param name="index">The tab to light, or -1.</param>
    /// <param name="hover">The tab under the pointer to report.</param>
    /// <returns><see langword="true"/> when the lit tab or the report changed.</returns>
    public bool ShowHover(int index, in TabHover hover)
    {
        var lit = HoverTab != index;
        HoverTab = index;
        var moved = HoveredTab != hover;
        if (!lit && !moved)
        {
            return false;
        }

        HoveredTab = hover;
        Invalidate(false);
        if (moved)
        {
            _hoveredTabChanged.OnNext(hover);
        }

        return true;
    }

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

    /// <summary>Asks for another page as the user would, and signals.</summary>
    public void RequestAdd()
    {
        if (IsEnabled && CanAddTabs)
        {
            _addRequested.OnNext(RxVoid.Default);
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
    public void RequestReorder(TabPage page, int from, int to) => _reorderRequested.OnNext(new(page, from, to));

    /// <summary>Reports a context action on a tab header.</summary>
    /// <param name="page">The tab's page.</param>
    /// <param name="index">The tab's index.</param>
    /// <param name="x">The pointer's x coordinate.</param>
    /// <param name="y">The pointer's y coordinate.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void RequestContext(TabPage page, int index, double x, double y) => _contextRequested.OnNext(new(page, index, x, y));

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
        _addRequested.OnCompleted();
        _addRequested.Dispose();
        _reorderRequested.OnCompleted();
        _reorderRequested.Dispose();
        _contextRequested.OnCompleted();
        _contextRequested.Dispose();
        _hoveredTabChanged.OnCompleted();
        _hoveredTabChanged.Dispose();
    }
}
