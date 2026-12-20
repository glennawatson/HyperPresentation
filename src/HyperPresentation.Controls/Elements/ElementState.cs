// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.ComponentModel;
using System.Diagnostics;
using HyperPresentation.Controls.Animation;
using HyperPresentation.Controls.Icons;
using HyperPresentation.Controls.Painting;
using HyperPresentation.Core.Layout;

namespace HyperPresentation.Controls.Elements;

/// <summary>The state every element keeps: its common settings, where it sits in a tree, and whether it was disposed.</summary>
[DebuggerDisplay("ElementState: {Name}")]
public sealed class ElementState : INotifyPropertyChanged
{
    /// <summary>Whether the element was disposed: 1 once it was.</summary>
    private int _disposed;

    /// <summary>The last change told of, kept so that a setting that changes over and over, as a slider's does in a drag, allocates once.</summary>
    private PropertyChangedEventArgs? _change;

    /// <summary>Raised with the name of each setting of the element that changed.</summary>
    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>Gets or sets the element's name.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Gets or sets a value indicating whether the element can be used.</summary>
    public bool IsEnabled { get; set; } = true;

    /// <summary>Gets or sets a value indicating whether the element is shown and takes room.</summary>
    public bool IsVisible { get; set; } = true;

    /// <summary>Gets or sets the width asked for, or NaN.</summary>
    public double Width { get; set; } = double.NaN;

    /// <summary>Gets or sets the height asked for, or NaN.</summary>
    public double Height { get; set; } = double.NaN;

    /// <summary>Gets or sets the share of a panel's spare room the element takes.</summary>
    public double Grow { get; set; }

    /// <summary>Gets or sets the edge of a dock panel the element keeps to.</summary>
    public DockSide Dock { get; set; }

    /// <summary>Gets or sets how solid the element and what is in it are drawn, from 0 to 1.</summary>
    public double Opacity { get; set; } = 1;

    /// <summary>Gets or sets how far right of its place the element is, in device pixels.</summary>
    public double OffsetX { get; set; }

    /// <summary>Gets or sets how far below its place the element is, in device pixels.</summary>
    public double OffsetY { get; set; }

    /// <summary>Gets or sets the tip shown when the pointer rests on the element.</summary>
    public string ToolTip { get; set; } = string.Empty;

    /// <summary>Gets or sets what the app tells screen readers about the element.</summary>
    public AccessibleHints Hints { get; set; } = AccessibleHints.None;

    /// <summary>Gets or sets the name of the style the element and what is in it are drawn with, or empty for none.</summary>
    public string Style { get; set; } = string.Empty;

    /// <summary>Gets or sets the menu opened on the element, which the element disposes with itself.</summary>
    public Menu? ContextMenu { get; set; }

    /// <summary>Gets or sets the panel that holds the element.</summary>
    public IElement? Parent { get; set; }

    /// <summary>Gets or sets where the element was last placed.</summary>
    public LayoutRect Bounds { get; set; }

    /// <summary>Gets or sets the host that draws the tree, set on the top element only.</summary>
    public ElementHost? Host { get; set; }

    /// <summary>
    /// Gets or sets the window title given to the top element before it was in a window, such as by a layout bound before it was
    /// shown; the host takes it when the tree attaches. <see langword="null"/> when none is waiting.
    /// </summary>
    public string? WaitingTitle { get; set; }

    /// <summary>
    /// Gets or sets the full screen state given to the top element before it was in a window, such as by a layout bound before it was
    /// shown; the host takes it when the tree attaches. <see langword="null"/> when none is waiting.
    /// </summary>
    public bool? WaitingFullScreen { get; set; }

    /// <summary>
    /// Gets or sets the theme given to the top element before it was in a window, such as by a layout bound before it was shown; the
    /// host takes it when the tree attaches. <see langword="null"/> when none is waiting.
    /// </summary>
    public Theming.ThemeKind? WaitingTheme { get; set; }

    /// <summary>
    /// Gets or sets the icons the layout the element is the top of needs, as the build wrote them into the end point; <see langword="null"/>
    /// when it needs none. They are loaded when the tree goes into a host, and let go with the element.
    /// </summary>
    public BakedScreen? Screen { get; set; }

    /// <summary>Gets or sets the hold the element has on its screen's loaded icons, or <see langword="null"/> before they are loaded and after they are let go.</summary>
    public IconLease? IconLease { get; set; }

    /// <summary>
    /// Gets or sets the storyboards of the layout the element is the top of, which are disposed with the element; <see langword="null"/>
    /// when it has none.
    /// </summary>
    public IReadOnlyList<Storyboard>? Storyboards { get; set; }

    /// <summary>Gets or sets the size the element asked for when last measured.</summary>
    public ControlSize Desired { get; set; }

    /// <summary>Gets or sets the look last made for the element's style, or <see langword="null"/> before it is drawn with one.</summary>
    /// <remarks>Internal: it is a cache of the painter's, and only right for the look it was made from.</remarks>
    internal StyledLook? StyledLook { get; set; }

    /// <summary>Gets or sets what keeps watch for the end of a panel whose children are loaded as they are needed, or <see langword="null"/>.</summary>
    internal EndWatch? EndWatch { get; set; }

    /// <summary>Gets or sets the storyboards started in the tree the element is the top of, while the tree is in no window.</summary>
    internal WaitingStoryboards? Started { get; set; }

    /// <summary>Tells whoever follows the element that a setting changed. It costs nothing while nobody does.</summary>
    /// <param name="element">The element, which the event gives as its sender.</param>
    /// <param name="propertyName">The setting's name.</param>
    public void RaisePropertyChanged(IElement element, string propertyName)
    {
        if (PropertyChanged is not { } changed)
        {
            return;
        }

        var change = _change;
        if (!string.Equals(change?.PropertyName, propertyName, StringComparison.Ordinal))
        {
            change = new(propertyName);
            _change = change;
        }

        changed(element, change!);
    }

    /// <summary>Marks the element disposed.</summary>
    /// <returns><see langword="true"/> the first time only, so the element's signals are completed once.</returns>
    public bool Retire()
    {
        var first = Interlocked.Exchange(ref _disposed, 1) == 0;
        ReleaseIcons();
        if (Storyboards is { } boards)
        {
            Storyboards = null;
            for (var i = 0; i < boards.Count; i++)
            {
                boards[i].Dispose();
            }
        }

        return first;
    }

    /// <summary>Lets go of the icons the element's screen loaded, which frees what no other open screen needs.</summary>
    public void ReleaseIcons()
    {
        IconLease?.Dispose();
        IconLease = null;
    }
}
