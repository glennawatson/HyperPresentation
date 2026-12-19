// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.ComponentModel.DataAnnotations;
using HyperPresentation.Core.Layout;

namespace HyperPresentation.Controls.Elements;

/// <summary>
/// One control in a window's element tree. An element holds only state: what it shows and whether it can be used. Measuring,
/// placing, drawing and input live in <see cref="ElementLayout"/>, <see cref="ElementPainter"/> and <see cref="ElementInput"/>.
/// Setting a property asks the window for a new frame, and for new layout when the change can move things. Disposing an element
/// completes its change signals, and a panel disposes its children. List <see cref="IGenerated"/> on a partial class
/// to have the build write these members, or implement them over an <see cref="ElementState"/> with <see cref="ElementChanges"/>.
/// </summary>
public interface IElement : IDisposable
{
    /// <summary>Gets the element's name, by which code finds it.</summary>
    string Name { get; init; }

    /// <summary>Gets or sets a value indicating whether the element can be used. A disabled element keeps its place and fades.</summary>
    bool IsEnabled { get; set; }

    /// <summary>Gets or sets a value indicating whether the element is shown and takes room.</summary>
    bool IsVisible { get; set; }

    /// <summary>Gets or sets the width asked for in device pixels, or NaN to take the measured width.</summary>
    [Range(0.0, double.PositiveInfinity)]
    double Width { get; set; }

    /// <summary>Gets or sets the height asked for in device pixels, or NaN to take the measured height.</summary>
    [Range(0.0, double.PositiveInfinity)]
    double Height { get; set; }

    /// <summary>Gets or sets the share of a panel's spare room along its direction the element takes; 0 takes none.</summary>
    [Range(0.0, double.PositiveInfinity)]
    double Grow { get; set; }

    /// <summary>Gets or sets the edge of a dock panel the element keeps to; <see cref="DockSide.None"/> takes the room the docked elements leave.</summary>
    DockSide Dock { get; set; }

    /// <summary>Gets or sets the tip shown when the pointer rests on the element; empty for none.</summary>
    string ToolTip { get; set; }

    /// <summary>
    /// Gets or sets the name of the style the element and everything in it are drawn with, one of the window's
    /// <see cref="Theming.ControlPalette.Styles"/>; empty for none. A style inside another adds to it.
    /// </summary>
    string Style
    {
        get => ElementState.Style;
        set => ElementState.Style = ElementChanges.Paint(this, ElementState.Style, ElementChanges.OrEmpty(value));
    }

    /// <summary>
    /// Gets or sets the menu a right click, the Menu key or Shift+F10 opens on the element, or <see langword="null"/> to use the
    /// nearest panel's above it. The element disposes the menu with itself, so elements share one by setting it on their panel.
    /// </summary>
    Menu? ContextMenu { get; set; }

    /// <summary>Gets the panel that holds the element, or <see langword="null"/> for the top of a tree.</summary>
    IElement? Parent { get; }

    /// <summary>Gets where the element was last placed, in device pixels.</summary>
    LayoutRect Bounds { get; }

    /// <summary>Gets the state every element keeps: its common settings and where it sits in a tree.</summary>
    ElementState ElementState { get; }

    /// <summary>Asks the host of the tree for a new frame, and new layout when <paramref name="layout"/> is set.</summary>
    /// <param name="layout">Whether the change can move or resize elements.</param>
    void Invalidate(bool layout);
}
