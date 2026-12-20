// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using HyperPresentation.Core.Layout;

namespace HyperPresentation.Controls.Elements;

/// <summary>
/// One control in a window's element tree. An element holds only state: what it shows and whether it can be used. Measuring,
/// placing, drawing and input live in <see cref="ElementLayout"/>, <see cref="ElementPainter"/> and <see cref="ElementInput"/>.
/// Setting a property asks the window for a new frame, and for new layout when the change can move things. Disposing an element
/// completes its change signals, and a panel disposes its children. <see cref="INotifyPropertyChanged.PropertyChanged"/> names every
/// setting that changes, whoever changed it; <see cref="Parent"/> and <see cref="Bounds"/> are results of layout, and report nothing. List <see cref="IGenerated"/> on a partial class
/// to have the build write these members, or implement them over an <see cref="ElementState"/> with <see cref="ElementChanges"/>.
/// </summary>
public interface IElement : INotifyPropertyChanged, IDisposable
{
    /// <inheritdoc/>
    event PropertyChangedEventHandler? INotifyPropertyChanged.PropertyChanged
    {
        add => ElementState.PropertyChanged += value;
        remove => ElementState.PropertyChanged -= value;
    }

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

    /// <summary>
    /// Gets or sets how solid the element and everything in it are drawn, from 0, not drawn at all, to 1. It keeps its room and can
    /// still be used and read, so hide an element nobody should use with <see cref="IsVisible"/>.
    /// </summary>
    [Range(0.0, 1.0)]
    double Opacity
    {
        get => ElementState.Opacity;
        set => ElementChanges.Paint(this, ElementState.Opacity, ElementChanges.Share(value), static (e, v) => e.ElementState.Opacity = v);
    }

    /// <summary>Gets or sets how far right of its place the element is drawn and used, in device pixels; what is around it stays put.</summary>
    double OffsetX
    {
        get => ElementState.OffsetX;
        set => ElementChanges.Layout(this, ElementState.OffsetX, double.IsFinite(value) ? value : 0, static (e, v) => e.ElementState.OffsetX = v);
    }

    /// <summary>Gets or sets how far below its place the element is drawn and used, in device pixels; what is around it stays put.</summary>
    double OffsetY
    {
        get => ElementState.OffsetY;
        set => ElementChanges.Layout(this, ElementState.OffsetY, double.IsFinite(value) ? value : 0, static (e, v) => e.ElementState.OffsetY = v);
    }

    /// <summary>Gets or sets the tip shown when the pointer rests on the element; empty for none.</summary>
    string ToolTip { get; set; }

    /// <summary>Gets or sets the name screen readers speak for the element; empty to use its text, the label before it or its tool tip.</summary>
    string AccessibleName
    {
        get => ElementState.Hints.Name;
        set => ElementChanges.Paint(this, ElementState.Hints, ElementState.Hints with { Name = ElementChanges.OrEmpty(value) }, static (e, v) => e.ElementState.Hints = v);
    }

    /// <summary>Gets or sets what the element is or holds, spoken after its name; empty to use its tool tip.</summary>
    string AccessibleDescription
    {
        get => ElementState.Hints.Description;
        set => ElementChanges.Paint(this, ElementState.Hints, ElementState.Hints with { Description = ElementChanges.OrEmpty(value) }, static (e, v) => e.ElementState.Hints = v);
    }

    /// <summary>Gets or sets what happens when the element is used, spoken last; empty for none.</summary>
    string AccessibleHint
    {
        get => ElementState.Hints.Hint;
        set => ElementChanges.Paint(this, ElementState.Hints, ElementState.Hints with { Hint = ElementChanges.OrEmpty(value) }, static (e, v) => e.ElementState.Hints = v);
    }

    /// <summary>Gets or sets the heading level of a label, 1 for the window's title to 6; 0 takes the level of its kind.</summary>
    [Range(0, AccessibleHints.DeepestHeading)]
    int AccessibleHeadingLevel
    {
        get => ElementState.Hints.HeadingLevel;
        set => ElementChanges.Paint(
            this,
            ElementState.Hints,
            ElementState.Hints with { HeadingLevel = Math.Clamp(value, 0, AccessibleHints.DeepestHeading) },
            static (e, v) => e.ElementState.Hints = v);
    }

    /// <summary>Gets or sets the part of the window a panel holds, which a screen reader user can jump to.</summary>
    AccessibleLandmark AccessibleLandmark
    {
        get => ElementState.Hints.Landmark;
        set => ElementChanges.Paint(this, ElementState.Hints, ElementState.Hints with { Landmark = value }, static (e, v) => e.ElementState.Hints = v);
    }

    /// <summary>
    /// Gets or sets a value indicating whether the element only decorates, so screen readers pass over it and what is in it. It has no
    /// effect on an element that holds something the keyboard can reach.
    /// </summary>
    bool IsDecorative
    {
        get => ElementState.Hints.IsDecorative;
        set => ElementChanges.Layout(this, ElementState.Hints, ElementState.Hints with { IsDecorative = value }, static (e, v) => e.ElementState.Hints = v);
    }

    /// <summary>Gets or sets a value indicating whether screen readers speak new words in the element as they appear, as they do for a status bar.</summary>
    bool AnnouncesChanges
    {
        get => ElementState.Hints.AnnouncesChanges;
        set => ElementChanges.Paint(this, ElementState.Hints, ElementState.Hints with { AnnouncesChanges = value }, static (e, v) => e.ElementState.Hints = v);
    }

    /// <summary>
    /// Gets or sets the name of the style the element and everything in it are drawn with, one of the window's
    /// <see cref="Theming.ControlPalette.Styles"/>; empty for none. A style inside another adds to it.
    /// </summary>
    string Style
    {
        get => ElementState.Style;
        set => ElementChanges.Paint(this, ElementState.Style, ElementChanges.OrEmpty(value), static (e, v) => e.ElementState.Style = v);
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
