// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using HyperPresentation.Controls.Painting;
using HyperPresentation.Core.Layout;

namespace HyperPresentation.Controls.Elements;

/// <summary>
/// Measures and places an element tree as KDE box layouts do: children one after another with the look's spacing, spare room
/// shared by their grow weights, and fields, sliders and nested panels stretched across a column while buttons, check boxes and
/// labels keep their own width, so a form lines up down its left edge. Measuring and placing allocate nothing.
/// </summary>
public static class ElementLayout
{
    /// <summary>The narrowest a dialog gets, in narrowest buttons: room for a row of four.</summary>
    private const int DialogButtons = 4;

    /// <summary>The rows of content a scrolled view asks for when nothing gives it a height.</summary>
    private const int ScrollRows = 6;

    /// <summary>Lays a host's tree out in its viewport if anything has changed since it was last laid out.</summary>
    /// <param name="host">The host.</param>
    /// <returns><see langword="true"/> when the tree was laid out.</returns>
    public static bool Update(ElementHost host)
    {
        ArgumentNullException.ThrowIfNull(host);
        if (!host.NeedsLayout)
        {
            return false;
        }

        _ = MeasureWithin(host.Look, host.Content, host.Viewport.Width);
        Arrange(host.Look, host.Content, host.Viewport);
        ArrangeDialogs(host);
        ArrangePopups(host);

        if (host.IsMenuOpen)
        {
            ElementMenus.Reflow(host);
        }

        host.Reader?.UpdateCanvasViewports();
        host.LaidOut();
        return true;
    }

    /// <summary>Measures an element and everything in it, and keeps each size for <see cref="Arrange"/>.</summary>
    /// <param name="look">The look.</param>
    /// <param name="element">The element.</param>
    /// <returns>The size the element asks for.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ControlSize Measure(ControlLook look, IElement element) => MeasureWithin(look, element, double.PositiveInfinity);

    /// <summary>Places an element and everything in it, from the sizes <see cref="Measure"/> kept.</summary>
    /// <param name="look">The look.</param>
    /// <param name="element">The element.</param>
    /// <param name="bounds">Where the element goes.</param>
    public static void Arrange(ControlLook look, IElement element, in LayoutRect bounds)
    {
        ArgumentNullException.ThrowIfNull(look);
        ArgumentNullException.ThrowIfNull(element);
        var state = element.ElementState;
        ArrangeAt(look, element, state is { OffsetX: 0, OffsetY: 0 } ? bounds : new(bounds.X + state.OffsetX, bounds.Y + state.OffsetY, bounds.Width, bounds.Height));
    }

    /// <summary>Gets the area a panel's children are laid out in, inside its padding and, for a group, below its heading.</summary>
    /// <param name="look">The look.</param>
    /// <param name="panel">The panel.</param>
    /// <param name="bounds">The panel's bounds.</param>
    /// <returns>The area.</returns>
    public static LayoutRect ContentOf(ControlLook look, IPanel panel, in LayoutRect bounds)
    {
        ArgumentNullException.ThrowIfNull(look);
        ArgumentNullException.ThrowIfNull(panel);
        var frame = panel is Group group ? FrameOf(look, group, bounds) : bounds;
        var padding = PaddingOf(look, panel);
        var heading = panel is Dialog dialog ? DialogHeading(look, dialog) : 0;
        return new(frame.X + padding, frame.Y + padding + heading, Math.Max(0, frame.Width - padding - padding), Math.Max(0, frame.Height - padding - padding - heading));
    }

    /// <summary>Gets the frame of a group: its bounds below the heading.</summary>
    /// <param name="look">The look.</param>
    /// <param name="group">The group.</param>
    /// <param name="bounds">The group's bounds.</param>
    /// <returns>The frame.</returns>
    public static LayoutRect FrameOf(ControlLook look, Group group, in LayoutRect bounds)
    {
        ArgumentNullException.ThrowIfNull(group);
        var heading = HeadingHeight(look, group);
        return new(bounds.X, bounds.Y + heading, bounds.Width, Math.Max(0, bounds.Height - heading));
    }

    /// <summary>
    /// Gets the box of a combo box's open list: below the box, or above it when there is more room there. It shows as many rows as fit,
    /// up to a dozen, and scrolls through the rest.
    /// </summary>
    /// <param name="host">The host.</param>
    /// <param name="combo">The combo box.</param>
    /// <returns>The list's box, rows inset by a gap at top and bottom.</returns>
    public static LayoutRect ListOf(ElementHost host, ComboBox combo)
    {
        ArgumentNullException.ThrowIfNull(host);
        ArgumentNullException.ThrowIfNull(combo);
        return ElementDropDowns.BoundsOf(host, combo);
    }

    /// <summary>Gets the most a scrolled view can be scrolled.</summary>
    /// <param name="scroll">The view.</param>
    /// <returns>The scroll in device pixels.</returns>
    public static double MostScroll(ScrollView scroll)
    {
        ArgumentNullException.ThrowIfNull(scroll);
        return Math.Max(0, scroll.Extent - scroll.Bounds.Height);
    }

    /// <summary>Gets the part of a scrolled view its content shows in, inside the bars of the directions it overflows.</summary>
    /// <param name="look">The look.</param>
    /// <param name="scroll">The view.</param>
    /// <param name="bounds">The view's box.</param>
    /// <returns>The part.</returns>
    public static LayoutRect ScrolledArea(ControlLook look, ScrollView scroll, in LayoutRect bounds)
    {
        var bar = look.Metrics.ScrollBarWidth + look.Metrics.Spacing;
        var across = scroll.ExtentAcross > bounds.Width;
        var down = scroll.Extent > bounds.Height - (across ? bar : 0);
        across |= scroll.ExtentAcross > bounds.Width - (down ? bar : 0);
        return new(bounds.X, bounds.Y, Math.Max(0, bounds.Width - (down ? bar : 0)), Math.Max(0, bounds.Height - (across ? bar : 0)));
    }

    /// <summary>Gets the height a dialog's heading takes inside its frame, with the space below it, or 0 when it has none.</summary>
    /// <param name="look">The look.</param>
    /// <param name="dialog">The dialog.</param>
    /// <returns>The height.</returns>
    public static double DialogHeading(ControlLook look, Dialog dialog) =>
        string.IsNullOrEmpty(dialog.Title) ? 0 : LabelPainter.Measure(look, dialog.Title, LabelKind.Heading).Height + look.Metrics.Spacing;

    /// <summary>Gets the gap around an open list's rows.</summary>
    /// <param name="look">The look.</param>
    /// <returns>The gap.</returns>
    public static int ListGap(ControlLook look) => look.Metrics.Spacing >> 1;

    /// <summary>Gets the height of a group's heading row, or 0 when it has none.</summary>
    /// <param name="look">The look.</param>
    /// <param name="group">The group.</param>
    /// <returns>The height.</returns>
    public static double HeadingHeight(ControlLook look, Group group) =>
        string.IsNullOrEmpty(group.Title) ? 0 : LabelPainter.Measure(look, group.Title, LabelKind.Heading).Height;

    /// <summary>Measures a panel from its visible children.</summary>
    /// <param name="look">The look.</param>
    /// <param name="panel">The panel.</param>
    /// <returns>The size.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ControlSize MeasurePanel(ControlLook look, IPanel panel) => MeasurePanel(look, panel, double.PositiveInfinity);

    /// <summary>Measures a panel's children, including the height required by wrapped bars.</summary>
    /// <param name="look">The look.</param>
    /// <param name="panel">The panel.</param>
    /// <param name="width">The available width.</param>
    /// <returns>The size the panel asks for.</returns>
    public static ControlSize MeasurePanel(ControlLook look, IPanel panel, double width)
    {
        var vertical = panel.Orientation == Orientation.Vertical;
        var spacing = SpacingOf(look, panel);
        var edge = PaddingOf(look, panel);
        var padding = edge + edge;
        var childWidth = vertical && panel is not ScrollView ? Math.Max(0, width - padding) : double.PositiveInfinity;
        var along = 0.0;
        var across = 0.0;
        IElement? last = null;
        var children = panel.Children;
        for (var i = 0; i < children.Count; i++)
        {
            var child = MeasureWithin(look, children[i], childWidth);
            if (!children[i].IsVisible)
            {
                continue;
            }

            along += vertical ? child.Height : child.Width;
            across = Math.Max(across, vertical ? child.Width : child.Height);
            along += ElementBars.GapBefore(panel, spacing, ref last, children[i]);
        }

        var size = vertical ? new ControlSize(across + padding, along + padding) : new ControlSize(along + padding, across + padding);
        return MeasurePanelFrame(look, panel, size, width, padding);
    }

    /// <summary>Places a panel's children along its direction.</summary>
    /// <param name="look">The look.</param>
    /// <param name="panel">The panel.</param>
    /// <param name="content">The area inside the panel's padding.</param>
    public static void ArrangeChildren(ControlLook look, IPanel panel, in LayoutRect content)
    {
        var vertical = panel.Orientation == Orientation.Vertical;
        var spacing = SpacingOf(look, panel);
        var children = panel.Children;
        var used = 0.0;
        var weights = 0.0;
        IElement? last = null;
        for (var i = 0; i < children.Count; i++)
        {
            var child = children[i];
            if (!child.IsVisible)
            {
                continue;
            }

            used += vertical ? child.ElementState.Desired.Height : child.ElementState.Desired.Width;
            weights += GrowOf(panel, child);
            used += ElementBars.GapBefore(panel, spacing, ref last, child);
        }

        var spare = (vertical ? content.Height : content.Width) - used;
        var at = vertical ? content.Y : content.X;
        last = null;
        for (var i = 0; i < children.Count; i++)
        {
            var child = children[i];
            if (!child.IsVisible)
            {
                child.ElementState.Bounds = default;
                continue;
            }

            at += ElementBars.GapBefore(panel, spacing, ref last, child);
            at = Place(look, child, content, vertical, at, ExtraFor(child, GrowOf(panel, child), vertical, spare, weights));
        }
    }

    /// <summary>Gets whether a control stretches across a column: fields, sliders, bars, lists and the kinds that ask to.</summary>
    /// <param name="child">The control.</param>
    /// <returns><see langword="true"/> when it does.</returns>
    public static bool StretchesAcross(IElement child) =>
        child is TextField or Slider { IsVertical: false } or ProgressBar or ComboBox or ListView || ElementKinds.Stretches(child);

    /// <summary>Gets the space between a panel's children.</summary>
    /// <param name="look">The look.</param>
    /// <param name="panel">The panel.</param>
    /// <returns>The space.</returns>
    public static double SpacingOf(ControlLook look, IPanel panel) => double.IsNaN(panel.Spacing) ? ElementBars.DefaultSpacing(look, panel) : panel.Spacing;

    /// <summary>Gets the space inside a panel's edge: the look's margin for a group, none for other panels, unless asked.</summary>
    /// <param name="look">The look.</param>
    /// <param name="panel">The panel.</param>
    /// <returns>The space.</returns>
    public static double PaddingOf(ControlLook look, IPanel panel) => double.IsNaN(panel.Padding) ? DefaultPadding(look, panel) : panel.Padding;

    /// <summary>Places an element and everything in it where it is drawn, which its offsets have already moved.</summary>
    /// <param name="look">The look.</param>
    /// <param name="element">The element.</param>
    /// <param name="bounds">Where the element is drawn.</param>
    private static void ArrangeAt(ControlLook look, IElement element, in LayoutRect bounds)
    {
        element.ElementState.Bounds = bounds;
        if (element is ScrollView scroll)
        {
            ArrangeScroll(look, scroll, bounds);
        }
        else if (element is TabView tabs)
        {
            ArrangeTabs(look, tabs, bounds);
        }
        else if (element is Canvas canvas)
        {
            canvas.ScrollBarWidth = look.Metrics.ScrollBarWidth;
            if (canvas.HasScrollExtent)
            {
                _ = ElementCanvasScrolling.Resize(canvas, canvas.Scroll.Extent);
            }
        }
        else if (element is IPanel panel and not MenuItem and not MenuButton && !ElementPanels.Arrange(look, panel, bounds))
        {
            // An item's children are its menu, which opens on its own, so they are never placed in the tree.
            var content = ContentOf(look, panel, bounds);
            if (ElementFlows.Wraps(panel))
            {
                _ = ElementFlows.Flow(look, panel, content, true);
            }
            else
            {
                ArrangeChildren(look, panel, content);
            }
        }
    }

    /// <summary>Measures a tree with a width constraint for wrapping command bars.</summary>
    /// <param name="look">The look.</param>
    /// <param name="element">The element.</param>
    /// <param name="width">The available width.</param>
    /// <returns>The size the element asks for.</returns>
    private static ControlSize MeasureWithin(ControlLook look, IElement element, double width)
    {
        ArgumentNullException.ThrowIfNull(look);
        ArgumentNullException.ThrowIfNull(element);
        var available = double.IsNaN(element.Width) ? width : Math.Min(width, element.Width);
        var measured = element.IsVisible ? MeasureCore(look, element, available) : default;
        if (element is ScrollView scroll)
        {
            measured = AskedByScroll(look, scroll, measured);
        }

        var size = element.IsVisible ? Asked(element, measured) : default;
        element.ElementState.Desired = size;
        return size;
    }

    /// <summary>
    /// Keeps the size of a scroll view's content, and gets the size the view asks for. One that grows down a column asks for all of its
    /// content, as it gives up what does not fit. Any other asks for a few rows, and a height can give it more.
    /// </summary>
    /// <param name="look">The look.</param>
    /// <param name="scroll">The view.</param>
    /// <param name="content">The size of its content.</param>
    /// <returns>The size, with room for the scroll bar beside content that may scroll.</returns>
    private static ControlSize AskedByScroll(ControlLook look, ScrollView scroll, in ControlSize content)
    {
        scroll.Extent = content.Height;
        scroll.ExtentAcross = content.Width;
        var grows = scroll.Grow > 0 && scroll.Parent is IPanel { Orientation: Orientation.Vertical };
        var height = grows ? content.Height : Math.Min(content.Height, look.Metrics.RowHeight * ScrollRows);
        var shown = double.IsNaN(scroll.Height) ? height : scroll.Height;
        var bar = scroll.IsVisible && (grows || content.Height > shown) ? look.Metrics.ScrollBarWidth + look.Metrics.Spacing : 0;
        return new(content.Width + bar, height);
    }

    /// <summary>Accounts for wrapping or headings after measuring a panel's children.</summary>
    /// <param name="look">The look.</param>
    /// <param name="panel">The panel.</param>
    /// <param name="size">The unconstrained frame size.</param>
    /// <param name="width">The available width.</param>
    /// <param name="padding">The sum of the two frame edges.</param>
    /// <returns>The size the panel asks for.</returns>
    private static ControlSize MeasurePanelFrame(ControlLook look, IPanel panel, in ControlSize size, double width, double padding)
    {
        if (size.Width > width && ElementFlows.Wraps(panel))
        {
            var usable = Math.Max(0, width - padding);
            return new(width, ElementFlows.Flow(look, panel, new(0, 0, usable, 0), false) + padding);
        }

        if (panel is Dialog dialog)
        {
            var heading = LabelPainter.Measure(look, dialog.Title, LabelKind.Heading);
            return new(Math.Max(size.Width, heading.Width + padding), size.Height + DialogHeading(look, dialog));
        }

        return panel is Group group ? WithHeading(look, group, size) : size;
    }

    /// <summary>
    /// Gets a child's grow weight. The only child of a dialog grows by itself, so in a window shorter than the dialog its content
    /// shrinks and the buttons below stay in view.
    /// </summary>
    /// <param name="panel">The panel.</param>
    /// <param name="child">The child.</param>
    /// <returns>The weight.</returns>
    private static double GrowOf(IPanel panel, IElement child) => child.Grow == 0 && panel is Dialog { Children.Count: 1 } ? 1 : child.Grow;

    /// <summary>
    /// Gets a child's share of a panel's spare room by its grow weight. Short of room, the growing children give it up, down to
    /// nothing, so a list or a tab view shrinks and scrolls rather than pushing a bar out of the window.
    /// </summary>
    /// <param name="child">The child.</param>
    /// <param name="grow">The child's grow weight.</param>
    /// <param name="vertical">Whether the panel runs down.</param>
    /// <param name="spare">The room left after every child's measured size; negative when short.</param>
    /// <param name="weights">The children's grow weights added up.</param>
    /// <returns>The room to add to the child, or take from it.</returns>
    private static double ExtraFor(IElement child, double grow, bool vertical, double spare, double weights)
    {
        // Weights that add up past the largest double, or a weight that is not a number, give no room rather than infinity or NaN.
        if (!double.IsFinite(weights) || weights <= 0 || !double.IsFinite(grow))
        {
            return 0;
        }

        // The share is worked out first, so a huge weight times the spare room cannot overflow.
        return Math.Max(spare * (grow / weights), -(vertical ? child.ElementState.Desired.Height : child.ElementState.Desired.Width));
    }

    /// <summary>Measures one element by its kind.</summary>
    /// <param name="look">The look.</param>
    /// <param name="element">The element.</param>
    /// <param name="width">The space available for wrapping.</param>
    /// <returns>The size.</returns>
    private static ControlSize MeasureCore(ControlLook look, IElement element, double width) => element switch
    {
        TabView tabs => MeasureTabs(look, tabs, width),
        MenuItem item => ToolButtonPainter.Measure(look, item.Access.Shown),
        IPanel panel => ElementPanels.Measure(look, panel) ?? MeasurePanel(look, panel, width),
        Label { Wraps: true } wrapping => ElementWrapping.MeasureLabel(look, wrapping, width),
        Label label => LabelPainter.Measure(look, label.Text, label.Kind, label.WidthTemplate),
        RichLabel rich => ElementRichLabels.Measure(look, rich, width),
        Button button => MeasureButton(look, button),
        CheckBox check => CheckPainter.Measure(look, check.Text),
        RadioButton radio => CheckPainter.Measure(look, radio.Text),
        _ => MeasureField(look, element),
    };

    /// <summary>Measures a push button, which on a bar is no wider than its icon and label.</summary>
    /// <param name="look">The look.</param>
    /// <param name="button">The button.</param>
    /// <returns>The size.</returns>
    private static ControlSize MeasureButton(ControlLook look, Button button)
    {
        var face = !ButtonFace.Of(look, button.IconName, button.Glyph).IsEmpty;
        return ElementBars.IsOnBar(button) ? ToolButtonPainter.Measure(look, button.Text, face) : ButtonPainter.Measure(look, button.Text, face);
    }

    /// <summary>Measures the elements that are not panels or text controls.</summary>
    /// <param name="look">The look.</param>
    /// <param name="element">The element.</param>
    /// <returns>The size.</returns>
    private static ControlSize MeasureField(ControlLook look, IElement element) => element switch
    {
        TextField field => ElementTextInput.Measure(look, field),
        Slider slider => SliderPainter.Measure(look, slider.IsVertical),
        ProgressBar => ProgressPainter.Measure(look),
        ComboBox combo => ComboBoxPainter.Measure(look, Widest(look, combo)),
        Separator => new(look.Metrics.Line + look.Metrics.Spacing, look.Metrics.Line + look.Metrics.Spacing),
        ListView list => ListPainter.Measure(look, list.VisibleRows),
        _ => ElementKinds.Measure(look, element) ?? default,
    };

    /// <summary>Adds a group's heading to the size of its frame.</summary>
    /// <param name="look">The look.</param>
    /// <param name="group">The group.</param>
    /// <param name="frame">The size of the frame.</param>
    /// <returns>The size of the whole group.</returns>
    private static ControlSize WithHeading(ControlLook look, Group group, in ControlSize frame)
    {
        var title = string.IsNullOrEmpty(group.Title) ? default : LabelPainter.Measure(look, group.Title, LabelKind.Heading);
        return new(Math.Max(frame.Width, title.Width), frame.Height + title.Height);
    }

    /// <summary>Measures a tab view: its strip over its largest page, so it keeps one size whichever page is open.</summary>
    /// <param name="look">The look.</param>
    /// <param name="tabs">The view.</param>
    /// <param name="available">The width the view has, which its pages wrap within.</param>
    /// <returns>The size.</returns>
    private static ControlSize MeasureTabs(ControlLook look, TabView tabs, double available)
    {
        var strip = 0.0;
        var width = 0.0;
        var height = 0.0;
        var margin = PaddingOf(look, tabs);
        var pageWidth = Math.Max(0, available - margin - margin);
        for (var i = 0; i < tabs.Children.Count; i++)
        {
            var page = MeasureWithin(look, tabs.Children[i], pageWidth);
            strip += TabPainter.Measure(look, TabStrip.FaceOf(look, tabs.Children[i])).Width;
            width = Math.Max(width, page.Width + margin + margin);
            height = Math.Max(height, page.Height + margin + margin);
        }

        return new(Math.Max(strip, width), TabStrip.HeightOf(look, tabs) + height);
    }

    /// <summary>Places a tab view's open page below its strip; the other pages are not placed and take no input.</summary>
    /// <param name="look">The look.</param>
    /// <param name="tabs">The view.</param>
    /// <param name="bounds">The view's bounds.</param>
    private static void ArrangeTabs(ControlLook look, TabView tabs, in LayoutRect bounds)
    {
        TabStrip.ShowSelected(look, tabs);

        // The pages or the strip may have moved under a pointer that did not.
        if (tabs.HoverTab >= 0)
        {
            _ = TabStrip.Hover(look, tabs, tabs.HoverX, TabStrip.Bounds(look, tabs).Y);
        }

        var strip = TabStrip.HeightOf(look, tabs);
        var margin = PaddingOf(look, tabs);
        var page = new LayoutRect(bounds.X + margin, bounds.Y + strip + margin, Math.Max(0, bounds.Width - margin - margin), Math.Max(0, bounds.Height - strip - margin - margin));
        for (var i = 0; i < tabs.Children.Count; i++)
        {
            if (i == tabs.SelectedIndex)
            {
                Arrange(look, tabs.Children[i], page);
            }
            else
            {
                tabs.Children[i].ElementState.Bounds = default;
            }
        }
    }

    /// <summary>Places every open dialog in the middle of the viewport, lower ones first.</summary>
    /// <param name="host">The host.</param>
    private static void ArrangeDialogs(ElementHost host)
    {
        for (var i = 0; i < host.StackedDialogs.Count; i++)
        {
            ArrangeDialog(host, (Dialog)host.StackedDialogs[i].Root);
        }

        if (host.Dialog is { } dialog)
        {
            ArrangeDialog(host, dialog);
        }
    }

    /// <summary>Places every open popup, lower ones first so a child popup can anchor to its parent.</summary>
    /// <param name="host">The host.</param>
    private static void ArrangePopups(ElementHost host)
    {
        for (var i = 0; i < host.StackedPopups.Count; i++)
        {
            ArrangePopup(host, host.StackedPopups[i].Root);
        }

        if (host.Popup is { } popup)
        {
            ArrangePopup(host, popup);
        }

        if (host.HoverCard is { } card)
        {
            ArrangePopup(host, card);
        }
    }

    /// <summary>Places a dialog in the middle of the viewport, as wide as it asks and no wider than the viewport allows.</summary>
    /// <param name="host">The host.</param>
    /// <param name="dialog">The dialog.</param>
    private static void ArrangeDialog(ElementHost host, Dialog dialog)
    {
        var look = host.Look;
        var viewport = host.Viewport;
        var margin = look.Metrics.Margin;
        var size = MeasureWithin(look, dialog, Math.Max(0, viewport.Width - margin - margin));
        var width = Math.Min(Math.Max(size.Width, look.Metrics.ButtonMinWidth * DialogButtons), Math.Max(0, viewport.Width - margin - margin));
        var height = Math.Min(size.Height, Math.Max(0, viewport.Height - margin - margin));
        var x = Math.Round(viewport.X + ((viewport.Width - width) * Ink.Half));
        var y = Math.Round(viewport.Y + ((viewport.Height - height) * Ink.Half));
        Arrange(look, dialog, new(x, y, width, height));
    }

    /// <summary>Places a popup under, above or directly over its anchor, kept inside the viewport.</summary>
    /// <param name="host">The host.</param>
    /// <param name="popup">The popup.</param>
    private static void ArrangePopup(ElementHost host, IElement popup)
    {
        var look = host.Look;
        var viewport = host.Viewport;
        var popover = popup as Popover;
        var anchor = popover?.AnchorRect ?? popup.Parent?.Bounds ?? default;
        var gap = ListGap(look);
        var size = Measure(look, popup);
        size = size with { Width = Math.Max(size.Width, anchor.Width) };
        double top;
        if (popover is { OverAnchor: true })
        {
            top = Math.Max(viewport.Y, Math.Min(anchor.Y, viewport.Bottom - size.Height));
        }
        else
        {
            var below = anchor.Bottom + gap;
            top = below + size.Height > viewport.Bottom && anchor.Y - gap - size.Height >= viewport.Y ? anchor.Y - gap - size.Height : below;
        }

        var left = Math.Max(viewport.X, Math.Min(anchor.X, viewport.Right - size.Width));
        Arrange(look, popup, new(left, top, size.Width, size.Height));
    }

    /// <summary>Places a scrolled view's content: as tall as it asks, moved up by the scroll, beside a scroll bar when it overflows.</summary>
    /// <param name="look">The look.</param>
    /// <param name="scroll">The view.</param>
    /// <param name="bounds">The view's bounds.</param>
    private static void ArrangeScroll(ControlLook look, ScrollView scroll, in LayoutRect bounds)
    {
        var view = ScrolledArea(look, scroll, bounds);
        scroll.Scroll = Math.Clamp(scroll.Scroll, 0, Math.Max(0, scroll.Extent - view.Height));
        scroll.ScrollAcross = Math.Clamp(scroll.ScrollAcross, 0, Math.Max(0, scroll.ExtentAcross - view.Width));
        var content = new LayoutRect(bounds.X - scroll.ScrollAcross, bounds.Y - scroll.Scroll, Math.Max(view.Width, scroll.ExtentAcross), Math.Max(view.Height, scroll.Extent));
        ArrangeChildren(look, scroll, ContentOf(look, scroll, content));
    }

    /// <summary>Places one child and gives the end of its room along the panel.</summary>
    /// <param name="look">The look.</param>
    /// <param name="child">The child.</param>
    /// <param name="content">The panel's content area.</param>
    /// <param name="vertical">Whether the panel runs top to bottom.</param>
    /// <param name="at">Where the child starts along the panel.</param>
    /// <param name="extra">The spare room the child takes.</param>
    /// <returns>Where the child ends along the panel.</returns>
    private static double Place(ControlLook look, IElement child, in LayoutRect content, bool vertical, double at, double extra)
    {
        var size = child.ElementState.Desired;
        var stretch = Stretches(child, vertical);
        LayoutRect bounds;
        if (vertical)
        {
            var width = stretch ? content.Width : Math.Min(size.Width, content.Width);
            bounds = new(content.X, Math.Round(at), width, Math.Round(size.Height + extra));
        }
        else
        {
            var height = stretch ? content.Height : Math.Min(size.Height, content.Height);
            bounds = new(Math.Round(at), Math.Round(content.Y + ((content.Height - height) * Ink.Half)), Math.Round(size.Width + extra), height);
        }

        Arrange(look, child, bounds);
        return at + (vertical ? size.Height : size.Width) + extra;
    }

    /// <summary>Gets whether a child is stretched across its panel.</summary>
    /// <param name="child">The child.</param>
    /// <param name="vertical">Whether the panel runs top to bottom.</param>
    /// <returns><see langword="true"/> for nested panels, separators and, with no size asked for, fields across a column and views down a row.</returns>
    private static bool Stretches(IElement child, bool vertical)
    {
        if (!double.IsNaN(vertical ? child.Width : child.Height))
        {
            return false;
        }

        return child is IPanel or Separator || (vertical ? StretchesAcross(child) : FillsArea(child));
    }

    /// <summary>Gets whether a control shows an area of content, such as a list or a page view, and so fills a row's height.</summary>
    /// <param name="child">The control.</param>
    /// <returns><see langword="true"/> when it does.</returns>
    private static bool FillsArea(IElement child) => child is ListView or IRowView or Canvas or SheetView or BlockList;

    /// <summary>Applies the size an element asks for in place of what it measured.</summary>
    /// <param name="element">The element.</param>
    /// <param name="measured">The measured size.</param>
    /// <returns>The size.</returns>
    private static ControlSize Asked(IElement element, in ControlSize measured) =>
        new(double.IsNaN(element.Width) ? measured.Width : element.Width, double.IsNaN(element.Height) ? measured.Height : element.Height);

    /// <summary>Gets the padding a panel has when none is asked: a dialog's, a group's and a tab page's margin, a bar's half spacing.</summary>
    /// <param name="look">The look.</param>
    /// <param name="panel">The panel.</param>
    /// <returns>The padding.</returns>
    private static double DefaultPadding(ControlLook look, IPanel panel) => panel switch
    {
        Dialog => look.Metrics.Margin + look.Metrics.Spacing,
        Group or Popover or Card or TabView => look.Metrics.Margin,
        ToolBar or StatusBar => look.Metrics.Spacing >> 1,
        _ => 0,
    };

    /// <summary>Gets the width of a combo box's longest item.</summary>
    /// <param name="look">The look.</param>
    /// <param name="combo">The combo box.</param>
    /// <returns>The width.</returns>
    private static double Widest(ControlLook look, ComboBox combo)
    {
        var widest = 0.0;
        var measured = combo.Items is IMeasuredRows { MeasuredRows: var first } ? first : combo.Items.Count;
        for (var i = 0; i < measured; i++)
        {
            widest = Math.Max(widest, Labels.Width(look, combo.Items[i], look.Body));
        }

        return widest;
    }
}
