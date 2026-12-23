// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using System.Text;
using HyperPresentation.Core.Accessibility;

namespace HyperPresentation.Platform.Browser;

/// <summary>Turns an element of the accessible tree into the ARIA role and attributes a browser gives a screen reader.</summary>
public static class AriaElements
{
    /// <summary>The ARIA role of an element with no meaning of its own, which is named by its text.</summary>
    private const string Generic = "";

    /// <summary>The ARIA role of a landmark whose kind ARIA has no name for.</summary>
    private const string Region = "region";

    /// <summary>The ARIA role of a set of related elements.</summary>
    private const string Group = "group";

    /// <summary>The value of an attribute that is so.</summary>
    private const string True = "true";

    /// <summary>The value of an attribute that is not so.</summary>
    private const string False = "false";

    /// <summary>The ARIA role of each kind of element.</summary>
    private static readonly Dictionary<AccessibleRole, string> Roles = new()
    {
        [AccessibleRole.Application] = Group,
        [AccessibleRole.Window] = Region,
        [AccessibleRole.Dialog] = "dialog",
        [AccessibleRole.Group] = Group,
        [AccessibleRole.Button] = "button",
        [AccessibleRole.CheckBox] = "checkbox",
        [AccessibleRole.RadioButton] = "radio",
        [AccessibleRole.ToggleButton] = "switch",
        [AccessibleRole.Edit] = "textbox",
        [AccessibleRole.List] = "listbox",
        [AccessibleRole.ListItem] = "option",
        [AccessibleRole.Menu] = "menu",
        [AccessibleRole.MenuBar] = "menubar",
        [AccessibleRole.MenuItem] = "menuitem",
        [AccessibleRole.ScrollBar] = "scrollbar",
        [AccessibleRole.Slider] = "slider",
        [AccessibleRole.SpinButton] = "spinbutton",
        [AccessibleRole.TabList] = "tablist",
        [AccessibleRole.TabItem] = "tab",
        [AccessibleRole.Tree] = "tree",
        [AccessibleRole.TreeItem] = "treeitem",
        [AccessibleRole.Table] = "table",
        [AccessibleRole.TableRow] = "row",
        [AccessibleRole.TableCell] = "cell",
        [AccessibleRole.ColumnHeader] = "columnheader",
        [AccessibleRole.Heading] = "heading",
        [AccessibleRole.Paragraph] = "paragraph",
        [AccessibleRole.Document] = "document",
        [AccessibleRole.Image] = "img",
        [AccessibleRole.Link] = "link",
        [AccessibleRole.Separator] = "separator",
        [AccessibleRole.ToolBar] = "toolbar",
        [AccessibleRole.StatusBar] = "status",
        [AccessibleRole.ProgressBar] = "progressbar",
        [AccessibleRole.ComboBox] = "combobox",
        [AccessibleRole.ToolTip] = "tooltip",
        [AccessibleRole.Section] = Group,
        [AccessibleRole.SplitPane] = Group,
        [AccessibleRole.Calendar] = Group,
    };

    /// <summary>The landmark kinds ARIA has a role for.</summary>
    private static readonly HashSet<string> Landmarks = [with(StringComparer.Ordinal), "banner", "complementary", "contentinfo", "form", "main", "navigation", "search"];

    /// <summary>The roles a browser names by the text inside them, on which a label is not allowed.</summary>
    private static readonly HashSet<string> NamedByText = [with(StringComparer.Ordinal), Generic, "paragraph", "heading"];

    /// <summary>The roles that are checked or not.</summary>
    private static readonly HashSet<string> Checkable = [with(StringComparer.Ordinal), "checkbox", "radio", "switch"];

    /// <summary>Finds the ARIA role of an element.</summary>
    /// <param name="role">The kind of element.</param>
    /// <param name="landmark">The kind of landmark, for a landmark.</param>
    /// <returns>The role, or empty for an element with no meaning of its own.</returns>
    public static string RoleOf(AccessibleRole role, string landmark)
    {
        ArgumentNullException.ThrowIfNull(landmark);
        if (role == AccessibleRole.Landmark)
        {
            return Landmarks.Contains(landmark) ? landmark : Region;
        }

        return Roles.GetValueOrDefault(role, Generic);
    }

    /// <summary>Describes an element as the page's ARIA mirror shows it.</summary>
    /// <param name="node">The element.</param>
    /// <returns>The role, name, text, description and attributes.</returns>
    public static AriaElement Describe(AccessibleNode node)
    {
        ArgumentNullException.ThrowIfNull(node);
        var role = RoleOf(node.Role, node.LandmarkType);
        var byText = NamedByText.Contains(role);
        return new(role, byText ? string.Empty : node.Name, byText ? node.Name : TextOf(node), DescriptionOf(node), AttributesOf(node, role));
    }

    /// <summary>Joins what an element is with what happens when it is used, which ARIA keeps as one description.</summary>
    /// <param name="node">The element.</param>
    /// <returns>The description, or empty.</returns>
    private static string DescriptionOf(AccessibleNode node)
    {
        if (node.Hint.Length == 0)
        {
            return node.Description;
        }

        return node.Description.Length == 0 ? node.Hint : $"{node.Description} {node.Hint}";
    }

    /// <summary>Finds the text inside an element that is not named by it: what a text entry holds, unless it hides it.</summary>
    /// <param name="node">The element.</param>
    /// <returns>The text, or empty.</returns>
    private static string TextOf(AccessibleNode node) =>
        node is { Role: AccessibleRole.Edit, Text: { } text } && (node.States & AccessibleStates.Protected) == 0 ? text.Value : string.Empty;

    /// <summary>Writes the ARIA attributes of an element's states, place and value.</summary>
    /// <param name="node">The element.</param>
    /// <param name="role">The element's ARIA role.</param>
    /// <returns>One <c>name=value</c> on each line.</returns>
    private static string AttributesOf(AccessibleNode node, string role)
    {
        var attributes = new StringBuilder();
        var states = node.States;
        Flag(attributes, "aria-disabled", (states & AccessibleStates.Enabled) == 0);
        Flag(attributes, "aria-hidden", (states & AccessibleStates.Showing) == 0);
        Flag(attributes, "aria-multiline", (states & AccessibleStates.MultiLine) != 0);
        Flag(attributes, "aria-readonly", (states & AccessibleStates.ReadOnly) != 0);
        Flag(attributes, "aria-required", (states & AccessibleStates.Required) != 0);
        Flag(attributes, "aria-invalid", (states & AccessibleStates.Invalid) != 0);
        Flag(attributes, "aria-busy", (states & AccessibleStates.Busy) != 0);
        Flag(attributes, "aria-modal", (states & AccessibleStates.Modal) != 0);
        Flag(attributes, "aria-pressed", (states & AccessibleStates.Pressed) != 0);
        if (Checkable.Contains(role))
        {
            var mixed = (states & AccessibleStates.Indeterminate) != 0;
            Add(attributes, "aria-checked", mixed ? "mixed" : Word((states & AccessibleStates.Checked) != 0));
        }

        if ((states & AccessibleStates.Expandable) != 0)
        {
            Add(attributes, "aria-expanded", Word((states & AccessibleStates.Expanded) != 0));
        }

        if ((states & AccessibleStates.Selectable) != 0)
        {
            Add(attributes, "aria-selected", Word((states & AccessibleStates.Selected) != 0));
        }

        if ((states & (AccessibleStates.Horizontal | AccessibleStates.Vertical)) != 0)
        {
            Add(attributes, "aria-orientation", (states & AccessibleStates.Vertical) != 0 ? "vertical" : "horizontal");
        }

        Count(attributes, "aria-level", node.HeadingLevel);
        Count(attributes, "aria-posinset", node.PositionInSet);
        Count(attributes, "aria-setsize", node.SetSize);
        Value(attributes, node.Value);
        return attributes.ToString();
    }

    /// <summary>Writes the attributes of what an element is set to.</summary>
    /// <param name="attributes">The attributes so far.</param>
    /// <param name="value">The value, or <see langword="null"/>.</param>
    private static void Value(StringBuilder attributes, AccessibleValue? value)
    {
        if (value is null)
        {
            return;
        }

        if (value.IsRange)
        {
            Add(attributes, "aria-valuenow", value.Current.ToString(CultureInfo.InvariantCulture));
            Add(attributes, "aria-valuemin", value.Minimum.ToString(CultureInfo.InvariantCulture));
            Add(attributes, "aria-valuemax", value.Maximum.ToString(CultureInfo.InvariantCulture));
        }

        if (value.Text.Length > 0)
        {
            // A line break would end the attribute where the page reads it, so the words go on one line.
            Add(attributes, "aria-valuetext", value.Text.ReplaceLineEndings(" "));
        }
    }

    /// <summary>Writes an attribute that is only there when it is so.</summary>
    /// <param name="attributes">The attributes so far.</param>
    /// <param name="name">The attribute's name.</param>
    /// <param name="on">Whether it is so.</param>
    private static void Flag(StringBuilder attributes, string name, bool on)
    {
        if (on)
        {
            Add(attributes, name, True);
        }
    }

    /// <summary>Writes an attribute that counts from one and is only there when it has a number.</summary>
    /// <param name="attributes">The attributes so far.</param>
    /// <param name="name">The attribute's name.</param>
    /// <param name="count">The number, or zero or less for none.</param>
    private static void Count(StringBuilder attributes, string name, int count)
    {
        if (count > 0)
        {
            Add(attributes, name, count.ToString(CultureInfo.InvariantCulture));
        }
    }

    /// <summary>Writes one attribute on a line of its own.</summary>
    /// <param name="attributes">The attributes so far.</param>
    /// <param name="name">The attribute's name.</param>
    /// <param name="value">The attribute's value.</param>
    private static void Add(StringBuilder attributes, string name, string value) =>
        _ = attributes.Append(name).Append('=').Append(value).Append('\n');

    /// <summary>Gives the ARIA word for a state that is so or not.</summary>
    /// <param name="on">Whether it is so.</param>
    /// <returns>The word.</returns>
    private static string Word(bool on) => on ? True : False;
}
