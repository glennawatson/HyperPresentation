// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Core.Layout;

namespace HyperPresentation.Controls.Tests;

/// <summary>
/// A view of rows written by hand: it has only the members its interfaces ask for, over an <see cref="Elements.ElementState"/>, and takes
/// the rest from the interfaces.
/// </summary>
[DebuggerDisplay("PlainElement {Name}")]
internal sealed class PlainElement : IRowView
{
    /// <inheritdoc/>
    public string Name { get; init; } = string.Empty;

    /// <inheritdoc/>
    public bool IsEnabled
    {
        get => ElementState.IsEnabled;
        set => ElementChanges.Paint(this, ElementState.IsEnabled, value, static (e, v) => e.ElementState.IsEnabled = v);
    }

    /// <inheritdoc/>
    public bool IsVisible
    {
        get => ElementState.IsVisible;
        set => ElementChanges.Visibility(this, value);
    }

    /// <inheritdoc/>
    public double Width
    {
        get => ElementState.Width;
        set => ElementChanges.Layout(this, ElementState.Width, value, static (e, v) => e.ElementState.Width = v);
    }

    /// <inheritdoc/>
    public double Height
    {
        get => ElementState.Height;
        set => ElementChanges.Layout(this, ElementState.Height, value, static (e, v) => e.ElementState.Height = v);
    }

    /// <inheritdoc/>
    public double Grow
    {
        get => ElementState.Grow;
        set => ElementChanges.Layout(this, ElementState.Grow, value, static (e, v) => e.ElementState.Grow = v);
    }

    /// <inheritdoc/>
    public DockSide Dock
    {
        get => ElementState.Dock;
        set => ElementChanges.Layout(this, ElementState.Dock, value, static (e, v) => e.ElementState.Dock = v);
    }

    /// <inheritdoc/>
    public string ToolTip
    {
        get => ElementState.ToolTip;
        set => ElementChanges.Paint(this, ElementState.ToolTip, value, static (e, v) => e.ElementState.ToolTip = v);
    }

    /// <inheritdoc/>
    public Menu? ContextMenu
    {
        get => ElementState.ContextMenu;
        set => ElementChanges.Value(this, ElementState.ContextMenu, value, static (e, v) => e.ElementState.ContextMenu = v);
    }

    /// <inheritdoc/>
    public int VisibleRows
    {
        get => RowViewState.VisibleRows;
        set => ElementChanges.Layout(this, RowViewState.VisibleRows, value, static (e, v) => e.RowViewState.VisibleRows = v);
    }

    /// <inheritdoc/>
    public ScrollBarVisibility BarVisibility
    {
        get => RowViewState.BarVisibility;
        set => ElementChanges.Layout(this, RowViewState.BarVisibility, value, static (e, v) => e.RowViewState.BarVisibility = v);
    }

    /// <inheritdoc/>
    public double ScrollStep
    {
        get => RowViewState.ScrollStep;
        set => ElementChanges.Value(this, RowViewState.ScrollStep, value, static (e, v) => e.RowViewState.ScrollStep = v);
    }

    /// <inheritdoc/>
    public double ThumbSize
    {
        get => RowViewState.ThumbSize;
        set => ElementChanges.Paint(this, RowViewState.ThumbSize, value, static (e, v) => e.RowViewState.ThumbSize = v);
    }

    /// <inheritdoc/>
    public ElementState ElementState { get; } = new();

    /// <inheritdoc/>
    public RowViewState RowViewState { get; } = new();

    /// <inheritdoc/>
    public IElement? Parent => ElementState.Parent;

    /// <inheritdoc/>
    public LayoutRect Bounds => ElementState.Bounds;

    /// <inheritdoc/>
    public int RowCount => 0;

    /// <inheritdoc/>
    public int CurrentRow => -1;

    /// <inheritdoc/>
    public void Invalidate(bool layout) => ElementChanges.Invalidate(this, layout);

    /// <inheritdoc/>
    public void ChooseRow(int row)
    {
        // It has no rows.
    }

    /// <inheritdoc/>
    public void ActivateRow()
    {
        // It has no rows.
    }

    /// <inheritdoc/>
    public void Dispose() => ElementState.ContextMenu?.Dispose();
}
