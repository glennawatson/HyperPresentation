// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using System.Runtime.Versioning;
using HyperPresentation.Core.Accessibility;

namespace HyperPresentation.Platform.MacOS;

/// <summary>Names each accessible role as AppKit's accessibility does, so VoiceOver speaks a control as the platform's own.</summary>
[SupportedOSPlatform("macos26.0")]
public static class MacRoles
{
    /// <summary>The role of an element VoiceOver should read as plain text.</summary>
    public static readonly string StaticText = "AXStaticText";

    /// <summary>The role of a container.</summary>
    private const string Group = "AXGroup";

    /// <summary>The subrole of an on or off switch.</summary>
    private const string SwitchSubrole = "AXSwitch";

    /// <summary>The AppKit roles, indexed by the app's role value.</summary>
    private static readonly string[] Roles =
    [
        "AXUnknown",
        "AXApplication",
        "AXWindow",
        "AXWindow", // Dialog, with the dialog subrole
        Group, // Panel
        Group,
        "AXButton",
        "AXCheckBox",
        "AXRadioButton",
        "AXCheckBox", // ToggleButton, with the switch subrole
        "AXTextField", // Edit; a multi-line field becomes a text area
        StaticText, // Label
        "AXList",
        StaticText, // ListItem
        "AXMenu",
        "AXMenuBar",
        "AXMenuItem",
        "AXScrollBar",
        "AXSlider",
        "AXIncrementor", // SpinButton
        "AXTabGroup", // TabList
        "AXRadioButton", // TabItem, as AppKit's tabs are
        "AXOutline", // Tree
        "AXRow", // TreeItem
        "AXTable",
        "AXRow", // TableRow
        "AXCell",
        "AXCell", // ColumnHeader
        "AXHeading",
        StaticText, // Paragraph
        Group, // Document
        "AXImage",
        "AXLink",
        "AXSplitter", // Separator
        "AXToolbar",
        Group, // StatusBar
        "AXProgressIndicator",
        "AXPopUpButton", // ComboBox
        Group, // Landmark
        "AXHelpTag", // ToolTip
        "AXScrollArea",
        Group, // Section
        "AXSplitGroup", // SplitPane
        "AXDateTimeArea", // Calendar
    ];

    /// <summary>Gets the AppKit role of a node.</summary>
    /// <param name="role">The app's role.</param>
    /// <param name="states">The node's states, which turn an editable field with several lines into a text area.</param>
    /// <returns>The AppKit role.</returns>
    public static string RoleOf(AccessibleRole role, AccessibleStates states)
    {
        if (role == AccessibleRole.Edit && (states & AccessibleStates.MultiLine) != 0)
        {
            return "AXTextArea";
        }

        return (uint)role < (uint)Roles.Length ? Roles[(int)role] : Roles[0];
    }

    /// <summary>Gets the AppKit subrole of a node, or <see langword="null"/> for none.</summary>
    /// <param name="role">The app's role.</param>
    /// <returns>The subrole.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static string? SubroleOf(AccessibleRole role) => SubroleOf(role, string.Empty);

    /// <summary>Gets the subrole of an element, which tells landmarks apart.</summary>
    /// <param name="role">The role.</param>
    /// <param name="landmark">The kind of landmark, or empty.</param>
    /// <returns>The subrole, or <see langword="null"/> for none.</returns>
    public static string? SubroleOf(AccessibleRole role, string landmark) => role switch
    {
        AccessibleRole.Landmark when landmark.Length > 0 => landmark switch
        {
            "main" => "AXLandmarkMain",
            "navigation" => "AXLandmarkNavigation",
            "search" => "AXLandmarkSearch",
            _ => "AXLandmarkRegion",
        },
        AccessibleRole.ToggleButton => SwitchSubrole,
        AccessibleRole.Dialog => "AXDialog",
        _ => null,
    };
}
