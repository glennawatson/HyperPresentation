// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Core.Accessibility;

namespace HyperPresentation.Controls.Elements;

/// <summary>Says what an element is to a screen reader: its role, name, value, states and actions.</summary>
internal static class ElementDescriptions
{
    /// <summary>The heading level of a heading label: a section heading under the window's title.</summary>
    private const int SectionLevel = 2;

    /// <summary>Gets the role an element has by its kind.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The role.</returns>
    internal static AccessibleRole OwnRoleOf(IElement element) => element switch
    {
        Dialog => AccessibleRole.Dialog,
        MenuBar => AccessibleRole.MenuBar,
        Menu => AccessibleRole.Menu,
        MenuItem { IsSeparator: true } => AccessibleRole.Separator,
        MenuItem => AccessibleRole.MenuItem,
        TabView => AccessibleRole.TabList,
        TabPage => AccessibleRole.TabItem,
        Group or ColorEditor or MediaPlayer => AccessibleRole.Group,
        StatusBar => AccessibleRole.StatusBar,
        MediaBar => AccessibleRole.ToolBar,
        IPanel => ElementKinds.Role(element) ?? AccessibleRole.Panel,
        Label { Kind: Painting.LabelKind.Heading or Painting.LabelKind.Title } => AccessibleRole.Heading,
        Label => AccessibleRole.Label,
        Button => AccessibleRole.Button,
        CheckBox => AccessibleRole.CheckBox,
        RadioButton => AccessibleRole.RadioButton,
        _ => FieldRoleOf(element),
    };

    /// <summary>Gets an element's heading level: the app's, else one for a title, two for a heading, none for anything else.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The level, or 0.</returns>
    internal static int HeadingLevel(IElement element) => element switch
    {
        Label { AccessibleHeadingLevel: > 0 and var given } => given,
        Label { Kind: Painting.LabelKind.Title } => 1,
        Label { Kind: Painting.LabelKind.Heading } => SectionLevel,
        _ => 0,
    };

    /// <summary>Gets the name a reader speaks for an element: the app's, else the element's own.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The name.</returns>
    internal static string NameOf(IElement element) => Said(element.ElementState.Hints.Name) ?? OwnNameOf(element);

    /// <summary>Gets the label that gives a control its name, which readers can then find from it.</summary>
    /// <param name="element">The control.</param>
    /// <returns>The label, or <see langword="null"/> when the control is named another way.</returns>
    internal static Label? NamingLabel(IElement element) =>
        ElementHints.LabelBefore(element) is { } label && string.Equals(label.Text, NameOf(element), StringComparison.Ordinal) ? label : null;

    /// <summary>Gets the value a reader follows for an element, to notice when it changes.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The text, level or choice, or <see langword="null"/>.</returns>
    internal static object? ValueOf(IElement element) => element switch
    {
        TextField field => field.Composed.IsComposing ? field.Composed.Text : field.Text,
        Slider slider => slider.Value,
        ProgressBar progress => progress.Value,
        ComboBox combo => combo.SelectedIndex,
        TabView tabs => tabs.SelectedIndex,
        ListView list => list.SelectedIndex,
        _ => ElementKinds.ValueOf(element),
    };

    /// <summary>Gets a text field's text for a screen reader, with any composed text in it; a password's is dots.</summary>
    /// <param name="shown">What the field shows.</param>
    /// <returns>The text, cursor and selection.</returns>
    internal static AccessibleText TextOf(ComposedText shown) =>
        new(shown.Text, shown.Caret, shown.SelectionStart, shown.SelectionStart + shown.SelectionLength);

    /// <summary>Gets the actions an element offers.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The actions' names.</returns>
    internal static string[] ActionsOf(IElement element) => element switch
    {
        CheckBox or MenuItem { IsCheckable: true, HasSubmenu: false } => ActionSets.Toggle,

        // UI Automation says a submenu is there, open or shut, only for an item that offers to expand.
        MenuItem { HasSubmenu: true, Parent: not MenuBar } => ActionSets.ExpandOrClick,
        Button or MenuItem { IsHeading: false, IsSeparator: false } => ActionSets.Click,
        RadioButton or TabPage => ActionSets.Select,
        _ => ElementKinds.Actions(element) ?? ActionSets.None,
    };

    /// <summary>Runs an action.</summary>
    /// <param name="action">The action.</param>
    /// <returns><see langword="true"/>.</returns>
    internal static bool Act(Action action)
    {
        action();
        return true;
    }

    /// <summary>Gets the states of a part, but for whether the keyboard is on it.</summary>
    /// <param name="owner">The element.</param>
    /// <param name="part">The part.</param>
    /// <returns>The states.</returns>
    internal static AccessibleStates PartStatesOf(IAccessibleParts owner, in AccessiblePart part)
    {
        var states = part.States;
        states |= owner.IsVisible ? AccessibleStates.Showing : AccessibleStates.None;
        states |= part.IsSelected ? AccessibleStates.Selected : AccessibleStates.None;
        if (!ElementInput.IsUsable(owner) || part.IsDisabled)
        {
            return states;
        }

        states |= AccessibleStates.Enabled;
        if (part.IsStatic)
        {
            return states;
        }

        // A part of a list can be chosen; one with a role of its own, such as a link, is pressed.
        states |= AccessibleStates.Focusable;
        return part.Role == AccessibleRole.Unknown ? states | AccessibleStates.Selectable : states;
    }

    /// <summary>Gets the actions a part offers.</summary>
    /// <param name="part">The part.</param>
    /// <returns>Opening or closing first for one that holds others, then choosing it.</returns>
    internal static string[] PartActionsOf(in AccessiblePart part)
    {
        if (part.IsStatic)
        {
            return ActionSets.None;
        }

        if ((part.States & AccessibleStates.Expandable) != 0)
        {
            return (part.States & AccessibleStates.Expanded) != 0 ? ActionSets.CollapseOrClick : ActionSets.ExpandOrClick;
        }

        return part.IsCheckable ? ActionSets.Toggle : ActionSets.Click;
    }

    /// <summary>Gets a radio button's place among the options of its set, which readers speak as "2 of 3".</summary>
    /// <param name="element">The element.</param>
    /// <returns>The place and count, both 0 for any other element.</returns>
    internal static SetPlace SetOf(IElement element)
    {
        if (element is not RadioButton radio || radio.Parent is not IPanel panel)
        {
            return default;
        }

        var position = 0;
        var size = 0;
        for (var i = 0; i < panel.Children.Count; i++)
        {
            if (panel.Children[i] is not RadioButton other || !string.Equals(other.GroupName, radio.GroupName, StringComparison.Ordinal))
            {
                continue;
            }

            size++;
            position = other == radio ? size : position;
        }

        return new(position, size);
    }

    /// <summary>Gets the states that come from an element's kind and value.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The states.</returns>
    internal static AccessibleStates KindStatesOf(IElement element) => element switch
    {
        CheckBox { IsIndeterminate: true } => AccessibleStates.Indeterminate,
        CheckBox { IsChecked: true } or RadioButton { IsChecked: true } or MenuItem { IsChecked: true } => AccessibleStates.Checked,
        TextField { Kind: TextFieldKind.MultiLine } => AccessibleStates.Editable | AccessibleStates.MultiLine,
        TextField { Kind: TextFieldKind.Password } => AccessibleStates.Editable | AccessibleStates.Protected,
        TextField => AccessibleStates.Editable,
        Slider or ProgressBar => AccessibleStates.Horizontal,
        ComboBox => AccessibleStates.Expandable,
        Dialog => AccessibleStates.Modal,
        _ => ElementKinds.States(element),
    };

    /// <summary>Gets whether the element or tab header can be focused.</summary>
    /// <param name="element">The element.</param>
    /// <returns>Whether a screen reader can focus it.</returns>
    internal static bool IsFocusable(IElement element) => ElementInput.IsFocusable(element) || (element is TabPage { Parent: TabView } && ElementInput.IsUsable(element));

    /// <summary>Gets the role of a field, slider, bar, combo box or separator.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The role.</returns>
    private static AccessibleRole FieldRoleOf(IElement element) => element switch
    {
        TextField => AccessibleRole.Edit,
        Slider => AccessibleRole.Slider,
        ProgressBar => AccessibleRole.ProgressBar,
        ComboBox => AccessibleRole.ComboBox,
        ListView => AccessibleRole.List,
        Separator => AccessibleRole.Separator,
        _ => ElementKinds.Role(element) ?? AccessibleRole.Unknown,
    };

    /// <summary>Gets the name an element has by itself: its label, heading or chosen item.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The name.</returns>
    private static string OwnNameOf(IElement element) => element switch
    {
        Group group => group.Title,
        Dialog dialog => dialog.Title,
        MenuItem item => item.Access.Shown,
        TabView tabs => tabs.SelectedPage?.Header ?? tabs.ToolTip,
        TabPage page => page.Header,
        Label label => label.Text,
        Button button => string.IsNullOrEmpty(button.Text) ? button.ToolTip : button.Text,
        CheckBox check => check.Text,
        RadioButton radio => radio.Text,
        TextField field => FieldName(field),
        ComboBox combo => ElementHints.LabelBefore(combo)?.Text ?? combo.SelectedText,
        ListView list => ElementHints.LabelBefore(list)?.Text ?? list.ToolTip,
        _ => KindNameOf(element),
    };

    /// <summary>
    /// Gets the name of any other element. One that is set to something is named by the label before it, so its choice is not said
    /// twice. An element with no words of its own takes its tooltip, else it has no name: the name a layout gives an element is for code.
    /// </summary>
    /// <param name="element">The element.</param>
    /// <returns>The name.</returns>
    private static string KindNameOf(IElement element) =>
        AccessibleValues.Of(element) is not null && ElementHints.LabelBefore(element) is { } label
            ? label.Text
            : Said(ElementKinds.NameOf(element)) ?? ElementHints.LabelBefore(element)?.Text ?? element.ToolTip;

    /// <summary>Gets the name of a text field: its hint, else the label before it, else its tooltip.</summary>
    /// <param name="field">The text field.</param>
    /// <returns>The name.</returns>
    private static string FieldName(TextField field) => field.Placeholder.Length > 0 ? field.Placeholder : ElementHints.LabelBefore(field)?.Text ?? field.ToolTip;

    /// <summary>Gets a name when it has text, so an empty name falls through to the next way of naming.</summary>
    /// <param name="name">The name.</param>
    /// <returns>The name, or <see langword="null"/> when it is empty.</returns>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    private static string? Said(string? name) => string.IsNullOrEmpty(name) ? null : name;
}
