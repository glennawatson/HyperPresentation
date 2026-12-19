// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using System.Runtime.CompilerServices;
using System.Runtime.Versioning;
using HyperPresentation.Core.Accessibility;

namespace HyperPresentation.Platform.Windows.Accessibility.Uia;

/// <summary>Reads the properties of an element that UI Automation asks for, from the element's node.</summary>
[SupportedOSPlatform("windows")]
public static class UiaProperties
{
    /// <summary>The name of the class UI Automation reports for every element.</summary>
    private const string ClassName = "HyperPresentation";

    /// <summary>The name of the framework UI Automation reports for every element.</summary>
    private const string FrameworkName = "HyperPresentation";

    /// <summary>The localized control type of a heading.</summary>
    private const string HeadingControlType = "heading";

    /// <summary>The localized control type of a landmark.</summary>
    private const string LandmarkControlType = "landmark";

    /// <summary>The orientation number of a horizontal element.</summary>
    private const int HorizontalOrientation = 1;

    /// <summary>The orientation number of a vertical element.</summary>
    private const int VerticalOrientation = 2;

    /// <summary>The readers, by property number.</summary>
    private static readonly Dictionary<int, PropertyReader> Readers = new()
    {
        [(int)UiaPropertyId.Name] = static node => ComVariant.FromString(node.Name),
        [(int)UiaPropertyId.ControlType] = static node => ComVariant.FromInt32((int)UiaRoles.ControlTypeOf(node.Role)),
        [(int)UiaPropertyId.LocalizedControlType] = LocalizedControlType,
        [(int)UiaPropertyId.HelpText] = HelpText,
        [(int)UiaPropertyId.FullDescription] = Description,
        [(int)UiaPropertyId.AutomationId] = AutomationId,
        [(int)UiaPropertyId.AcceleratorKey] = static node => Words(node.Keys.Shortcut),
        [(int)UiaPropertyId.AccessKey] = AccessKey,
        [(int)UiaPropertyId.ClassName] = static _ => ComVariant.FromString(ClassName),
        [(int)UiaPropertyId.FrameworkId] = static _ => ComVariant.FromString(FrameworkName),
        [(int)UiaPropertyId.ProcessId] = static _ => ComVariant.FromInt32(Environment.ProcessId),
        [(int)UiaPropertyId.NativeWindowHandle] = static node => ComVariant.FromInt32((int)node.WindowNumber),
        [(int)UiaPropertyId.IsEnabled] = static node => State(node, AccessibleStates.Enabled),
        [(int)UiaPropertyId.IsKeyboardFocusable] = static node => State(node, AccessibleStates.Focusable),
        [(int)UiaPropertyId.HasKeyboardFocus] = static node => State(node, AccessibleStates.Focused),
        [(int)UiaPropertyId.IsRequiredForForm] = static node => State(node, AccessibleStates.Required),
        [(int)UiaPropertyId.WindowIsModal] = static node => State(node, AccessibleStates.Modal),
        [(int)UiaPropertyId.IsOffscreen] = static node => ComVariant.FromBoolean(!Has(node, AccessibleStates.Showing)),
        [(int)UiaPropertyId.IsControlElement] = static _ => ComVariant.FromBoolean(true),
        [(int)UiaPropertyId.IsContentElement] = static _ => ComVariant.FromBoolean(true),
        [(int)UiaPropertyId.IsPassword] = static node => State(node, AccessibleStates.Protected),
        [(int)UiaPropertyId.IsDialog] = static node => ComVariant.FromBoolean(node.Role == AccessibleRole.Dialog),
        [(int)UiaPropertyId.Orientation] = Orientation,
        [(int)UiaPropertyId.HeadingLevel] = HeadingLevel,
        [(int)UiaPropertyId.LandmarkType] = LandmarkType,
        [(int)UiaPropertyId.LocalizedLandmarkType] = LocalizedLandmarkType,
        [(int)UiaPropertyId.PositionInSet] = static node => node.PositionInSet > 0 ? ComVariant.FromInt32(node.PositionInSet) : default,
        [(int)UiaPropertyId.SizeOfSet] = static node => node.SetSize > 0 ? ComVariant.FromInt32(node.SetSize) : default,
        [(int)UiaPropertyId.ToggleState] = static node => ComVariant.FromInt32((int)ToggleOf(node)),
        [(int)UiaPropertyId.ExpandCollapseState] = static node => ComVariant.FromInt32((int)ExpandOf(node)),
        [(int)UiaPropertyId.SelectionItemIsSelected] = static node => State(node, AccessibleStates.Selected),
        [(int)UiaPropertyId.ValueValue] = static node => node.Text is not null || node.Value?.Text.Length > 0 ? ComVariant.FromString(WordsOf(node)) : default,
        [(int)UiaPropertyId.RangeValueValue] = static node => node.Value is { IsRange: true } value ? ComVariant.FromDouble(value.Current) : default,
        [(int)UiaPropertyId.ValueIsReadOnly] = static node => ComVariant.FromBoolean(IsReadOnly(node)),
        [(int)UiaPropertyId.IsDataValidForForm] = static node => ComVariant.FromBoolean(!Has(node, AccessibleStates.Invalid)),
    };

    /// <summary>A function that reads one property of an element.</summary>
    /// <param name="node">The element.</param>
    /// <returns>The value, or an empty variant when the element has none.</returns>
    private delegate ComVariant PropertyReader(AccessibleNode node);

    /// <summary>Gets the words of an element's value: its own text, else what it is set to.</summary>
    /// <param name="node">The element.</param>
    /// <returns>The words.</returns>
    public static string WordsOf(AccessibleNode node)
    {
        ArgumentNullException.ThrowIfNull(node);
        return node.Role == AccessibleRole.Edit && node.Text is { } typed
            ? typed.Value
            : node.Value?.Text ?? node.Text?.Value ?? string.Empty;
    }

    /// <summary>Gets whether the user cannot change an element's text.</summary>
    /// <param name="node">The element.</param>
    /// <returns><see langword="true"/> when it is not editable or is read only.</returns>
    public static bool IsReadOnly(AccessibleNode node)
    {
        ArgumentNullException.ThrowIfNull(node);
        return !Has(node, AccessibleStates.Editable) || Has(node, AccessibleStates.ReadOnly);
    }

    /// <summary>Gets whether a reader can set the number of an element's range.</summary>
    /// <param name="node">The element.</param>
    /// <returns><see langword="true"/> when it cannot: it only shows a level, is read only or is disabled.</returns>
    public static bool IsRangeReadOnly(AccessibleNode node)
    {
        ArgumentNullException.ThrowIfNull(node);
        return node.Role == AccessibleRole.ProgressBar || Has(node, AccessibleStates.ReadOnly) || !Has(node, AccessibleStates.Enabled);
    }

    /// <summary>Gets the toggle state an element's flags stand for.</summary>
    /// <param name="node">The element.</param>
    /// <returns>The state.</returns>
    public static ToggleState ToggleOf(AccessibleNode node)
    {
        if (Has(node, AccessibleStates.Indeterminate))
        {
            return ToggleState.Indeterminate;
        }

        return Has(node, AccessibleStates.Checked) ? ToggleState.On : ToggleState.Off;
    }

    /// <summary>Gets the open or closed state an element's flags stand for.</summary>
    /// <param name="node">The element.</param>
    /// <returns>The state.</returns>
    public static ExpandCollapseState ExpandOf(AccessibleNode node)
    {
        if (!Has(node, AccessibleStates.Expandable))
        {
            return ExpandCollapseState.LeafNode;
        }

        return Has(node, AccessibleStates.Expanded) ? ExpandCollapseState.Expanded : ExpandCollapseState.Collapsed;
    }

    /// <summary>Reads a property of an element.</summary>
    /// <param name="propertyId">The property, a <see cref="UiaPropertyId"/>.</param>
    /// <param name="node">The element.</param>
    /// <returns>The value, or an empty variant when the provider has none.</returns>
    /// <remarks>Internal: it returns the internal VARIANT mirror type.</remarks>
    internal static ComVariant Read(int propertyId, AccessibleNode node) => Readers.TryGetValue(propertyId, out var reader) ? reader(node) : default;

    /// <summary>Reads a text property, giving empty text for an element that has none or is gone.</summary>
    /// <param name="node">The element, or <see langword="null"/>.</param>
    /// <param name="property">The property.</param>
    /// <returns>The text.</returns>
    /// <remarks>Internal: it returns the internal VARIANT mirror type.</remarks>
    internal static ComVariant TextOf(AccessibleNode? node, UiaPropertyId property)
    {
        var words = node is null ? default : Read((int)property, node);
        return words == default ? ComVariant.FromString(string.Empty) : words;
    }

    /// <summary>Checks whether an element has a state.</summary>
    /// <param name="node">The element.</param>
    /// <param name="flag">The state.</param>
    /// <returns>Whether it has it.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static bool Has(AccessibleNode node, AccessibleStates flag) => (node.States & flag) != 0;

    /// <summary>Reads whether a flag is set.</summary>
    /// <param name="node">The element.</param>
    /// <param name="flag">The flag.</param>
    /// <returns>A Boolean variant.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static ComVariant State(AccessibleNode node, AccessibleStates flag) => ComVariant.FromBoolean(Has(node, flag));

    /// <summary>Reads the description, when there is one.</summary>
    /// <param name="node">The element.</param>
    /// <returns>The description, or an empty variant.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static ComVariant Description(AccessibleNode node) => Words(node.Description);

    /// <summary>Reads what happens when the element is used, or its description when nothing says so.</summary>
    /// <param name="node">The element.</param>
    /// <returns>The words, or an empty variant.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static ComVariant HelpText(AccessibleNode node) => Words(node.Hint.Length > 0 ? node.Hint : node.Description);

    /// <summary>Reads the name tools find an element by: the one code gives it, else its number.</summary>
    /// <param name="node">The element.</param>
    /// <returns>The name.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static ComVariant AutomationId(AccessibleNode node) =>
        ComVariant.FromString(node.Identifier.Length > 0 ? node.Identifier : node.Id.ToString(CultureInfo.InvariantCulture));

    /// <summary>Reads the key that chooses the element while it is on the screen: the whole chord for a menu title, such as "Alt+F".</summary>
    /// <param name="node">The element.</param>
    /// <returns>The key, or an empty variant.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static ComVariant AccessKey(AccessibleNode node) =>
        Words(node.Keys.Sequence.Length > 0 && !node.Keys.Sequence.Contains(':', StringComparison.Ordinal) ? node.Keys.Sequence : node.Keys.Mnemonic);

    /// <summary>Gives words as a value, when there are any.</summary>
    /// <param name="words">The words.</param>
    /// <returns>The value, or an empty variant.</returns>
    private static ComVariant Words(string words) => words.Length > 0 ? ComVariant.FromString(words) : default;

    /// <summary>Reads the localized control type of headings and landmarks, which have no control type of their own.</summary>
    /// <param name="node">The element.</param>
    /// <returns>The name, or an empty variant when the standard one is right.</returns>
    private static ComVariant LocalizedControlType(AccessibleNode node) =>
        node.Role switch
        {
            AccessibleRole.Heading => ComVariant.FromString(HeadingControlType),
            AccessibleRole.Landmark => ComVariant.FromString(LandmarkControlType),
            _ => default,
        };

    /// <summary>Reads which way an element lies.</summary>
    /// <param name="node">The element.</param>
    /// <returns>The orientation, or an empty variant when it has none.</returns>
    private static ComVariant Orientation(AccessibleNode node)
    {
        if (Has(node, AccessibleStates.Horizontal))
        {
            return ComVariant.FromInt32(HorizontalOrientation);
        }

        return Has(node, AccessibleStates.Vertical) ? ComVariant.FromInt32(VerticalOrientation) : default;
    }

    /// <summary>Reads the level of a heading.</summary>
    /// <param name="node">The element.</param>
    /// <returns>The level, or an empty variant for anything else.</returns>
    private static ComVariant HeadingLevel(AccessibleNode node) => node.HeadingLevel > 0 ? ComVariant.FromInt32(UiaRoles.HeadingLevelNumber(node.HeadingLevel)) : default;

    /// <summary>Reads the kind of a landmark.</summary>
    /// <param name="node">The element.</param>
    /// <returns>The kind, or an empty variant for anything else.</returns>
    private static ComVariant LandmarkType(AccessibleNode node) => node.LandmarkType.Length > 0 ? ComVariant.FromInt32(UiaRoles.LandmarkNumber(node.LandmarkType)) : default;

    /// <summary>Reads the spoken name of a landmark's kind.</summary>
    /// <param name="node">The element.</param>
    /// <returns>The name, or an empty variant for anything else.</returns>
    private static ComVariant LocalizedLandmarkType(AccessibleNode node) => node.LandmarkType.Length > 0 ? ComVariant.FromString(node.LandmarkType) : default;
}
