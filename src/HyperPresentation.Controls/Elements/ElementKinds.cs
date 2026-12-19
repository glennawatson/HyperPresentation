// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Painting;
using HyperPresentation.Core.Accessibility;
using HyperPresentation.Core.Input;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Controls.Elements;

/// <summary>
/// The behaviour of the elements beyond the first set: how each is measured, drawn, pressed, keyed and published. The core
/// layout, painter, input and accessibility helpers ask here for any kind they do not know, so each kind's behaviour stays in
/// one place.
/// </summary>
public static class ElementKinds
{
    /// <summary>Measures an element of a kind kept here.</summary>
    /// <param name="look">The look.</param>
    /// <param name="element">The element.</param>
    /// <returns>The size, or <see langword="null"/> for a kind not kept here.</returns>
    public static ControlSize? Measure(ControlLook look, IElement element) => element switch
    {
        Spacer => default(ControlSize),
        Switch toggle => SwitchPainter.Measure(look, toggle.Text),
        Link link => LinkPainter.Measure(look, link.Text),
        Breadcrumb crumbs => BreadcrumbPainter.Measure(look, crumbs.Items),
        BusyIndicator => BusyPainter.Measure(look),
        _ => ElementFeedback.Measure(look, element) ?? MeasureInputs(look, element),
    };

    /// <summary>Measures the input kinds kept here.</summary>
    /// <param name="look">The look.</param>
    /// <param name="element">The element.</param>
    /// <returns>The size, or <see langword="null"/>.</returns>
    public static ControlSize? MeasureInputs(ControlLook look, IElement element) => element switch
    {
        NumberBox number => new ControlSize(TextFieldPainter.Measure(look, number.Columns).Width + StepperPainter.Width(look), look.Metrics.ControlHeight),
        SegmentedControl segments => SegmentPainter.Measure(look, segments.Items),
        ToolButton tool => ToolButtonPainter.Measure(look, tool.VisibleText, tool.Icon is not null || tool.Glyph != Shapes.GlyphKind.None || Icons.IconPainter.Find(look, tool.IconName) is not null),
        IRowView view => ElementRows.Measure(look, view),
        CalendarView => CalendarPainter.Measure(look),
        DatePicker picker => ElementDates.Measure(look, picker),
        TimePicker => ElementTimes.Measure(look),
        ColorPicker colors => ElementColors.Measure(look, colors),
        ImageView image => ElementImages.Measure(image),
        InkPad => ElementInk.Measure(look),
        Canvas { Parent: MediaBar bar } seek when bar.IsSeek(seek) => ElementMediaBars.MeasureSeek(look),
        Canvas { Parent: MediaPlayer player } picture when player.IsPicture(picture) => ElementMediaPlayers.MeasurePicture(player),
        Canvas => ElementCanvases.Measure(look),
        SheetView => ElementSheets.Measure(look),
        ShortcutField => ElementShortcuts.Measure(look),
        _ => ElementChoices.Measure(look, element) ?? ElementTokens.Measure(look, element) ?? ElementStepIndicators.Measure(look, element)
            ?? ElementRangeSliders.Measure(look, element) ?? ElementCharts.Measure(look, element) ?? ElementShapes.Measure(look, element),
    };

    /// <summary>Gets whether an element of a kind kept here stretches across a column.</summary>
    /// <param name="element">The element.</param>
    /// <returns><see langword="true"/> when it does.</returns>
    public static bool Stretches(IElement element) => element is InfoBar or IRowView or Canvas or SheetView or Meter or EmptyState
        || ElementChoices.Stretches(element) || ElementTokens.Stretches(element) || ElementRangeSliders.Owns(element) || ElementWrapping.Owns(element);

    /// <summary>Gets whether an element of a kind kept here takes the keyboard.</summary>
    /// <param name="element">The element.</param>
    /// <returns><see langword="true"/> when it does.</returns>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    public static bool TakesKeyboard(IElement element) =>
        element is (IKeyboardElement and not SplitView { Divider.Width: <= 0 }) or Canvas { IsFocusable: true } or SheetView or ToolBar { More.Width: > 0 }
        || ElementInfoBars.TakesKeyboard(element)
        || ElementChoices.Owns(element) || ElementTokens.TakesKeyboard(element) || ElementStepIndicators.Owns(element) || ElementRichLabels.TakesKeyboard(element);

    /// <summary>Draws an element of a kind kept here.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="host">The host.</param>
    /// <param name="element">The element.</param>
    /// <param name="state">Its state.</param>
    public static void Draw(IFramePass pass, ElementHost host, IElement element, ControlState state)
    {
        var look = host.Look;
        var bounds = element.Bounds;
        switch (element)
        {
            case Switch toggle:
            {
                SwitchPainter.Draw(pass, look, bounds, toggle.Text, toggle.IsOn, state);
                break;
            }

            case Link link:
            {
                LinkPainter.Draw(pass, look, bounds, link.Text, state);
                break;
            }

            case Breadcrumb crumbs:
            {
                BreadcrumbPainter.Draw(pass, look, bounds, crumbs.Items, crumbs.HoverCrumb, crumbs.FocusCrumb, state);
                break;
            }

            case SheetView sheets:
            {
                ElementSheetPainter.Draw(pass, host, sheets, state);
                break;
            }

            case BusyIndicator { IsActive: true }:
            {
                BusyPainter.Draw(pass, look, bounds, host.Clock);
                host.IsAnimating |= !look.ReduceMotion;
                break;
            }

            default:
            {
                if (!ElementFeedback.Draw(pass, look, element, state) && !ElementChoices.Draw(pass, look, element, state) && !ElementTokens.Draw(pass, look, element, state)
                    && !ElementShortcuts.Draw(pass, host, element, state) && !ElementStepIndicators.Draw(pass, look, element, state)
                    && !ElementRangeSliders.Draw(pass, look, element, state) && !ElementRichLabels.Draw(pass, look, element, state)
                    && !DrawGraphics(pass, look, element, state))
                {
                    DrawInput(pass, host, element, state);
                }

                break;
            }
        }
    }

    /// <summary>Draws the input kinds kept here.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="host">The host.</param>
    /// <param name="element">The element.</param>
    /// <param name="state">Its state.</param>
    public static void DrawInput(IFramePass pass, ElementHost host, IElement element, ControlState state)
    {
        var look = host.Look;
        var bounds = element.Bounds;
        switch (element)
        {
            case NumberBox number:
            {
                var editor = number.Editor;
                var room = StepperPainter.Width(look);
                var content = ElementTextInput.ContentOf(editor, string.Empty, 0, room);
                TextFieldPainter.Draw(pass, look, bounds, content, state, host.Clip);
                StepperPainter.Draw(pass, look, bounds, state);
                break;
            }

            case SegmentedControl segments:
            {
                SegmentPainter.Draw(pass, look, bounds, segments.Items, segments.SelectedIndex, segments.HoverSegment, state);
                break;
            }

            case ToolButton tool:
            {
                ToolButtonPainter.Draw(pass, look, tool, tool.IsChecked ? state | ControlState.Checked : state);
                break;
            }

            case IRowView view:
            {
                ElementRowPainter.Draw(pass, host, view, state);
                break;
            }

            case CalendarView or DatePicker or TimePicker:
            {
                DrawDates(pass, host, element, state);
                break;
            }

            case ColorPicker colors:
            {
                ElementColors.Draw(pass, host, colors, state);
                break;
            }

            case ImageView or InkPad:
            {
                DrawPictures(pass, look, element, state);
                break;
            }

            case Canvas canvas:
            {
                ElementCanvases.Draw(pass, host, canvas, state);
                break;
            }

            default:
            {
                // A spacer, an idle indicator and kinds this layer does not know draw nothing.
                break;
            }
        }
    }

    /// <summary>Does what a click on an element of a kind kept here does.</summary>
    /// <param name="host">The host.</param>
    /// <param name="element">The element.</param>
    /// <param name="x">Where the click came up, across.</param>
    /// <param name="y">Where the click came up, down.</param>
    public static void Click(ElementHost host, IElement element, double x, double y)
    {
        switch (element)
        {
            case Switch toggle:
            {
                toggle.Toggle();
                break;
            }

            case Link link:
            {
                link.Click();
                break;
            }

            case InfoBar info when InfoBarPainter.CloseBounds(host.Look, info.Bounds).Contains(x, y):
            {
                info.Close();
                break;
            }

            case NumberBox number:
            {
                var direction = StepperPainter.DirectionAt(host.Look, number.Bounds, x, y);
                number.Change(number.Value + (direction * (number.Step > 0 ? number.Step : 1)));
                break;
            }

            case SegmentedControl segments:
            {
                segments.Choose(SegmentPainter.SegmentAt(segments.Bounds, segments.Items.Count, x));
                break;
            }

            case Breadcrumb crumbs:
            {
                ElementBreadcrumbs.Press(host, crumbs, x);
                break;
            }

            case ToolButton tool:
            {
                tool.Click();
                break;
            }

            case ToolBar bar:
            {
                ElementToolBars.Open(host, bar);
                break;
            }

            default:
            {
                ClickChooser(host, element, x, y);
                break;
            }
        }
    }

    /// <summary>Lets an element of a kind kept here use a key.</summary>
    /// <param name="host">The host.</param>
    /// <param name="element">The element.</param>
    /// <param name="key">The key.</param>
    /// <param name="held">The modifiers held.</param>
    /// <returns><see langword="true"/> when the key was used.</returns>
    public static bool Key(ElementHost host, IElement element, Key key, KeyModifiers held) => element switch
    {
        Switch toggle when key == Core.Input.Key.Space => Do(toggle.Toggle),
        Link link when key is Core.Input.Key.Space or Core.Input.Key.Enter => Do(link.Click),
        ToolButton tool when key is Core.Input.Key.Space or Core.Input.Key.Enter => Do(tool.Click),
        NumberBox number => NumberKey(host, number, key, held),
        SegmentedControl segments => SegmentKey(segments, key),
        Breadcrumb crumbs => ElementBreadcrumbs.Key(crumbs, key),
        MenuButton button => ElementPanels.MenuKey(host, button, key),
        ToolBar bar => ElementToolBars.Key(host, bar, key),
        Expander or SplitView or Carousel => ElementPanels.Key(element, key),
        IRowView view => ElementRows.Key(host, view, key, held),
        CalendarView calendar => ElementDates.Key(host, calendar, key, held),
        DatePicker picker => ElementDates.Key(host, picker, key, held),
        TimePicker time => ElementTimes.Key(host, time, key),
        ColorPicker colors => ElementColors.Key(host, colors, key),
        _ => FamilyKey(element, key),
    };

    /// <summary>Lets an element of a kind kept here take typed text.</summary>
    /// <param name="element">The element the keyboard is on.</param>
    /// <param name="character">The character.</param>
    /// <returns><see langword="true"/> when it took it.</returns>
    public static bool Type(IElement element, System.Text.Rune character)
    {
        if (element is TimePicker time)
        {
            return ElementTimes.Type(time, character);
        }

        if (element is ItemSpinner or ComboBox)
        {
            return ElementChoices.Type(element, character);
        }

        if (element is not NumberBox number || !TextInputRules.Allows(TextCharacterSet.DecimalNumber, character))
        {
            return false;
        }

        ElementTextInput.Insert(number.Editor, character);
        number.ReadTyped();
        return true;
    }

    /// <summary>Lights the part of an element of a kind kept here under the pointer.</summary>
    /// <param name="host">The host.</param>
    /// <param name="element">The element.</param>
    /// <param name="x">The pointer's x.</param>
    /// <param name="y">The pointer's y.</param>
    /// <returns><see langword="true"/> when the lit part changed.</returns>
    public static bool Hover(ElementHost host, IElement element, double x, double y)
    {
        if (element is Breadcrumb crumbs)
        {
            return ElementBreadcrumbs.Hover(host, crumbs, x);
        }

        if (element is IRowView view)
        {
            return ElementRows.Hover(host, view, x, y);
        }

        if (element is CalendarView calendar)
        {
            return ElementDates.Hover(host, calendar, x, y);
        }

        if (element is ColorPicker colors)
        {
            return ElementColors.Hover(host, colors, x, y);
        }

        if (element is not SegmentedControl segments)
        {
            return FamilyHover(host.Look, element, x, y);
        }

        var segment = SegmentPainter.SegmentAt(segments.Bounds, segments.Items.Count, x);
        if (segment == segments.HoverSegment)
        {
            return false;
        }

        segments.HoverSegment = segment;
        segments.Invalidate(false);
        return true;
    }

    /// <summary>Lights the part under the pointer of an element the chooser, token, step, carousel or range families keep.</summary>
    /// <param name="look">The look.</param>
    /// <param name="element">The element.</param>
    /// <param name="x">The pointer's x.</param>
    /// <param name="y">The pointer's y.</param>
    /// <returns><see langword="true"/> when the lit part changed.</returns>
    public static bool FamilyHover(ControlLook look, IElement element, double x, double y) =>
        ElementChoices.Hover(look, element, x) || ElementTokens.Hover(look, element, x) || ElementStepIndicators.Hover(look, element, x)
        || ElementCarousels.Hover(look, element, x, y) || ElementRangeSliders.Hover(look, element, x) || ElementRichLabels.Hover(look, element, x, y)
        || ElementCharts.Hover(element, x, y);

    /// <summary>Puts out the lit part of an element the pointer left.</summary>
    /// <param name="element">The element.</param>
    public static void Leave(IElement element)
    {
        if (element is SegmentedControl segments)
        {
            segments.HoverSegment = -1;
        }
        else if (element is Breadcrumb crumbs)
        {
            crumbs.HoverCrumb = -1;
        }
        else if (element is IRowView view)
        {
            ElementRows.Leave(view);
        }
        else if (element is CalendarView calendar)
        {
            calendar.HoverCell = -1;
        }
        else if (element is ColorPicker colors)
        {
            colors.HoverSwatch = -1;
        }
        else
        {
            ElementChoices.Leave(element);
            ElementTokens.Leave(element);
            ElementStepIndicators.Leave(element);
            ElementCarousels.Leave(element);
            ElementRangeSliders.Leave(element);
            ElementRichLabels.Leave(element);
            ElementCharts.Leave(element);
        }
    }

    /// <summary>Gets the role of an element of a kind kept here.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The role, or <see langword="null"/>.</returns>
    public static AccessibleRole? Role(IElement element) => element switch
    {
        Switch or ToolButton { IsToggle: true } => AccessibleRole.ToggleButton,
        Link => AccessibleRole.Link,
        NumberBox or TimePicker => AccessibleRole.SpinButton,
        SegmentedControl => AccessibleRole.TabList,
        Breadcrumb => AccessibleRole.Landmark,
        ToolButton or MenuButton => AccessibleRole.Button,
        ToolBar => AccessibleRole.ToolBar,
        StatusBar or InfoBar => AccessibleRole.StatusBar,
        BusyIndicator => AccessibleRole.ProgressBar,
        Spacer or Grid => AccessibleRole.Panel,
        Expander or RadioGroup or ColorEditor => AccessibleRole.Group,
        TreeView => AccessibleRole.Tree,
        Table => AccessibleRole.Table,
        DatePicker => AccessibleRole.ComboBox,
        CalendarView => AccessibleRole.Calendar,
        ColorPicker or TileView => AccessibleRole.List,
        ImageView => AccessibleRole.Image,
        SplitView => AccessibleRole.SplitPane,
        Canvas canvas => canvas.Role,
        SheetView => AccessibleRole.Document,
        _ => FamilyRole(element),
    };

    /// <summary>Gets the role of an element the feedback, chooser or token families keep.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The role, or <see langword="null"/>.</returns>
    public static AccessibleRole? FamilyRole(IElement element) =>
        ElementFeedback.RoleOf(element) ?? ElementChoices.RoleOf(element) ?? ElementTokens.RoleOf(element) ?? ElementShortcuts.RoleOf(element) ?? ElementStepIndicators.RoleOf(element)
        ?? ElementCarousels.RoleOf(element) ?? ElementRangeSliders.RoleOf(element) ?? ElementRichLabels.RoleOf(element) ?? MediaAndInkRole(element);

    /// <summary>Gets the name a reader speaks for an element the feedback, chooser, token or shortcut families keep.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The name, or <see langword="null"/>.</returns>
    public static string? FamilyName(IElement element) =>
        ElementFeedback.NameOf(element) ?? ElementChoices.NameOf(element) ?? ElementTokens.NameOf(element) ?? ElementShortcuts.NameOf(element) ?? ElementStepIndicators.NameOf(element)
        ?? ElementRichLabels.NameOf(element) ?? ElementInk.NameOf(element)
        ?? ElementCharts.NameOf(element) ?? ElementShapes.NameOf(element);

    /// <summary>Gets the value a reader follows for an element the feedback, chooser or shortcut families keep.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The value, or <see langword="null"/>.</returns>
    public static object? FamilyValue(IElement element) =>
        ElementFeedback.ValueOf(element) ?? ElementChoices.ValueOf(element) ?? ElementShortcuts.ValueOf(element) ?? ElementStepIndicators.ValueOf(element)
        ?? ElementCarousels.ValueOf(element) ?? ElementRangeSliders.ValueOf(element) ?? ElementRichLabels.ValueOf(element) ?? ElementMediaBars.ValueOf(element)
        ?? ElementCharts.ValueOf(element) ?? ElementMediaPlayers.ValueOf(element);

    /// <summary>Gets the name a reader speaks for an element of a kind kept here.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The name, or <see langword="null"/>.</returns>
    public static string? NameOf(IElement element) => element switch
    {
        Switch toggle => toggle.Text,
        Link link => link.Text,
        Breadcrumb crumbs => string.Join(" › ", crumbs.Items),
        InfoBar info => string.IsNullOrEmpty(info.Title) ? info.Message : $"{info.Title}: {info.Message}",
        BusyIndicator busy => busy.Text,
        SegmentedControl segments => segments.SelectedIndex < segments.Items.Count ? segments.Items[segments.SelectedIndex] : null,
        ToolButton tool => tool.SpokenName,
        Expander expander => expander.Header,
        MenuButton button => string.IsNullOrEmpty(button.Text) ? button.ToolTip : button.Text,
        TreeView tree => tree.SelectedNode?.Text,
        TileView { SelectedIndex: >= 0 } tiles => tiles.Tiles[tiles.SelectedIndex].Caption,
        Table { SelectedIndex: >= 0 } table => RowParts.WordsOf(table, table.Rows[table.SelectedIndex]),
        DatePicker picker => picker.Shown.Length > 0 ? picker.Shown : picker.Placeholder,
        CalendarView calendar => calendar.Title,
        ColorPicker colors => ElementColors.NameOf(colors),
        ColorEditor editor => ElementColors.Hex(editor.Color, editor.ShowAlpha),
        ImageView image => image.Description,
        Canvas canvas => canvas.Label,
        SheetView sheets => SheetReadings.NameOf(sheets),
        _ => FamilyName(element),
    };

    /// <summary>Gets the value a reader follows for an element of a kind kept here.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The value, or <see langword="null"/>.</returns>
    public static object? ValueOf(IElement element) => element switch
    {
        Switch toggle => toggle.IsOn,
        NumberBox number => number.Value,
        SegmentedControl segments => segments.SelectedIndex,
        SplitView split => split.Position,
        Table table => table.SelectedIndex,
        TileView { IsMultiSelect: true } tiles => tiles.CheckedTiles.Count,
        DatePicker picker => picker.Shown,
        TimePicker time => time.Shown,
        CalendarView calendar => ElementDates.ValueOf(calendar),
        ColorPicker colors => ElementColors.Hex(colors.SelectedColor),
        SheetView sheets => sheets.CurrentSheet + 1,

        // A canvas that stands for a slider, as the colour editor's square and bars do, keeps its spoken value in its label, unless
        // the element family that owns the canvas, as the media bar owns its seek bar, says a value of its own.
        Canvas { Role: AccessibleRole.Slider } canvas => FamilyValue(canvas) ?? canvas.Label,
        _ => FamilyValue(element),
    };

    /// <summary>Gets the states of an element of a kind kept here.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The states.</returns>
    public static AccessibleStates States(IElement element) => element switch
    {
        Switch { IsOn: true } or ToolButton { IsChecked: true } => AccessibleStates.Checked | AccessibleStates.Pressed,
        NumberBox => AccessibleStates.Editable,
        BusyIndicator { IsActive: true } => AccessibleStates.Busy,
        Expander { IsExpanded: true } => AccessibleStates.Expandable | AccessibleStates.Expanded,
        Expander or MenuButton => AccessibleStates.Expandable,
        SplitView { IsStacked: true } => AccessibleStates.Vertical,
        SplitView or RangeSlider => AccessibleStates.Horizontal,
        SheetView { Reader: not null } => AccessibleStates.ReadOnly | AccessibleStates.MultiLine,
        TileView { IsMultiSelect: true } tiles => tiles.IsChecked(tiles.SelectedIndex) ? AccessibleStates.Selectable | AccessibleStates.Checked : AccessibleStates.Selectable,
        _ => ElementChoices.StatesOf(element) | ElementTokens.StatesOf(element) | ElementShortcuts.StatesOf(element),
    };

    /// <summary>Gets the actions of an element of a kind kept here.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The actions, or <see langword="null"/>.</returns>
    public static string[]? Actions(IElement element) => element switch
    {
        Switch or Tag { IsCheckable: true } or TileView { IsMultiSelect: true } => ActionSets.Toggle,
        Link or ToolButton or Tag { IsRemovable: true } or InfoBar { IsClosable: true } => ActionSets.Click,
        Expander { IsExpanded: true } => ActionSets.Collapse,
        Expander => ActionSets.Expand,
        _ => null,
    };

    /// <summary>Does a reader's action on an element of a kind kept here.</summary>
    /// <param name="element">The element.</param>
    /// <returns><see langword="true"/> when the element has an action.</returns>
    public static bool Act(IElement element) => element switch
    {
        Switch toggle => Do(toggle.Toggle),
        Link link => Do(link.Click),
        ToolButton tool => Do(tool.Click),
        Expander expander => Do(expander.Toggle),
        Tag { IsCheckable: true } tag => Do(tag.Toggle),
        TileView { IsMultiSelect: true } tiles => Do(tiles.ToggleCurrent),
        Tag { IsRemovable: true } tag => Do(tag.Remove),
        InfoBar { IsClosable: true } info => Do(info.Close),
        _ => false,
    };

    /// <summary>Lets an element the chooser, token, step, range slider, rich label or chart families keep use a key.</summary>
    /// <param name="element">The element.</param>
    /// <param name="key">The key.</param>
    /// <returns><see langword="true"/> when the key was used.</returns>
    private static bool FamilyKey(IElement element, Key key) =>
        ElementChoices.Key(element, key) || ElementTokens.Key(element, key) || ElementStepIndicators.Key(element, key) || ElementRangeSliders.Key(element, key)
        || ElementRichLabels.Key(element, key) || ElementCharts.Key(element, key) || ElementInfoBars.Key(element, key);

    /// <summary>Draws a chart, sparkline or shape.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="element">The element.</param>
    /// <param name="state">Its state.</param>
    /// <returns><see langword="true"/> when it was one of them.</returns>
    private static bool DrawGraphics(IFramePass pass, ControlLook look, IElement element, ControlState state) =>
        ElementCharts.Draw(pass, look, element, state) || ElementShapes.Draw(pass, look, element, state);

    /// <summary>Gets the role of a chart, sparkline or shape.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The role, or <see langword="null"/>.</returns>
    private static AccessibleRole? GraphicsRole(IElement element) => ElementCharts.RoleOf(element) ?? ElementShapes.RoleOf(element);

    /// <summary>Gets the role of an element the ink, media bar or graphics families keep.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The role, or <see langword="null"/>.</returns>
    private static AccessibleRole? MediaAndInkRole(IElement element) =>
        ElementInk.RoleOf(element) ?? ElementMediaBars.RoleOf(element) ?? GraphicsRole(element);

    /// <summary>Draws a calendar, date picker or time picker.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="host">The host.</param>
    /// <param name="element">The element.</param>
    /// <param name="state">Its state.</param>
    private static void DrawDates(IFramePass pass, ElementHost host, IElement element, ControlState state)
    {
        if (element is CalendarView calendar)
        {
            ElementDates.Draw(pass, host, calendar, state);
        }
        else if (element is DatePicker picker)
        {
            ElementDates.Draw(pass, host, picker, state);
        }
        else if (element is TimePicker time)
        {
            ElementTimes.Draw(pass, host, time, state);
        }
    }

    /// <summary>Draws an image view's picture or an ink pad's ink.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="element">The element.</param>
    /// <param name="state">Its state.</param>
    private static void DrawPictures(IFramePass pass, ControlLook look, IElement element, ControlState state)
    {
        if (element is ImageView image)
        {
            ElementImages.Draw(pass, look, image);
        }
        else if (element is InkPad pad)
        {
            ElementInk.Draw(pass, look, pad, state);
        }
    }

    /// <summary>Does what a click on an expander, calendar or picker does.</summary>
    /// <param name="host">The host.</param>
    /// <param name="element">The element.</param>
    /// <param name="x">Where the click came up, across.</param>
    /// <param name="y">Where the click came up, down.</param>
    private static void ClickChooser(ElementHost host, IElement element, double x, double y)
    {
        switch (element)
        {
            case Expander expander:
            {
                expander.Toggle();
                break;
            }

            case MenuButton button:
            {
                ElementPanels.Click(host, button, x);
                break;
            }

            case CalendarView calendar:
            {
                ElementDates.Click(host, calendar, x, y);
                break;
            }

            case DatePicker picker:
            {
                ElementDates.Open(host, picker);
                break;
            }

            case TimePicker time:
            {
                ElementTimes.Click(host, time, x, y);
                break;
            }

            case ColorPicker colors:
            {
                ElementColors.Click(host, colors, x, y);
                break;
            }

            default:
            {
                // Other kinds act on the press, or not at all.
                _ = ElementChoices.Click(host.Look, element, x, y) || ElementTokens.Click(host.Look, element, x) || ElementStepIndicators.Click(host.Look, element, x)
                    || ElementCarousels.Click(host.Look, element, x, y) || ElementRichLabels.Click(host.Look, element, x, y)
                    || ElementCharts.Click(element, x, y);
                break;
            }
        }
    }

    /// <summary>Handles a key on a number box: the arrows and page keys step, Home and End go to the ends, Enter tidies, others edit.</summary>
    /// <param name="host">The host.</param>
    /// <param name="number">The box.</param>
    /// <param name="key">The key.</param>
    /// <param name="held">The modifiers held.</param>
    /// <returns><see langword="true"/> when the key was used.</returns>
    private static bool NumberKey(ElementHost host, NumberBox number, Key key, KeyModifiers held)
    {
        var step = number.Step > 0 ? number.Step : 1;
        double? value = key switch
        {
            Core.Input.Key.Up => number.Value + step,
            Core.Input.Key.Down => number.Value - step,
            Core.Input.Key.PageUp => number.Value + number.PageStep,
            Core.Input.Key.PageDown => number.Value - number.PageStep,
            _ => null,
        };
        if (value is { } chosen)
        {
            number.Change(chosen);
            return true;
        }

        if (key == Core.Input.Key.Enter)
        {
            number.Enter(number.Value);
            return true;
        }

        if (!ElementTextInput.Key(number.Editor, key, held, host.Clipboard))
        {
            return false;
        }

        number.ReadTyped();
        return true;
    }

    /// <summary>Handles a key on a segmented control: Left and Right choose the segment beside, Home and End the ends.</summary>
    /// <param name="segments">The control.</param>
    /// <param name="key">The key.</param>
    /// <returns><see langword="true"/> when the key was used.</returns>
    private static bool SegmentKey(SegmentedControl segments, Key key)
    {
        int? segment = key switch
        {
            Core.Input.Key.Left => segments.SelectedIndex - 1,
            Core.Input.Key.Right => segments.SelectedIndex + 1,
            Core.Input.Key.Home => 0,
            Core.Input.Key.End => segments.Items.Count - 1,
            _ => null,
        };
        if (segment is not { } chosen)
        {
            return false;
        }

        segments.Choose(Math.Clamp(chosen, 0, Math.Max(0, segments.Items.Count - 1)));
        return true;
    }

    /// <summary>Runs an action.</summary>
    /// <param name="action">The action.</param>
    /// <returns><see langword="true"/>.</returns>
    private static bool Do(Action action)
    {
        action();
        return true;
    }
}
