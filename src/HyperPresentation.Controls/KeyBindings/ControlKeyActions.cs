// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Immutable;
using HyperPresentation.Core.Input;

namespace HyperPresentation.Controls.KeyBindings;

/// <summary>
/// The commands every control shares, with the keys the controls use today. A control reads these keys through the registry: a key
/// someone rebinds to one of these commands is turned into the command's own key before any control sees it, so one rebinding changes
/// lists, menus, trees, tables, fields, sliders, tabs and every other control that takes the same command. A command is listed once,
/// so each default chord belongs to exactly one command.
/// </summary>
public static class ControlKeyActions
{
    /// <summary>Gets the category of the commands that move within a control.</summary>
    public static string Moving { get; } = "Moving around";

    /// <summary>Gets the category of the commands that choose, press or close.</summary>
    public static string Choosing { get; } = "Choosing";

    /// <summary>Gets the category of the commands that edit text.</summary>
    public static string Editing { get; } = "Editing text";

    /// <summary>Gets the category of the commands that move between controls and tabs.</summary>
    public static string Switching { get; } = "Switching controls and tabs";

    /// <summary>Gets the category of the commands that open menus.</summary>
    public static string Menus { get; } = "Menus";

    /// <summary>Gets the category of the commands that zoom a view.</summary>
    public static string Zoom { get; } = "Zoom";

    /// <summary>Gets the commands, in the order they are listed.</summary>
    public static ImmutableArray<KeyAction> All { get; } =
    [
        Command("controls.up", "Move up", Moving, "Go to the item above, or step a value up.", Key.Up, KeyModifiers.None),
        Command("controls.down", "Move down", Moving, "Go to the item below, or step a value down.", Key.Down, KeyModifiers.None),
        Command("controls.left", "Move left", Moving, "Go to the item on the left, or one letter back.", Key.Left, KeyModifiers.None),
        Command("controls.right", "Move right", Moving, "Go to the item on the right, or one letter forward.", Key.Right, KeyModifiers.None),
        Command("controls.pageUp", "Page up", Moving, "Go up by one screen.", Key.PageUp, KeyModifiers.None),
        Command("controls.pageDown", "Page down", Moving, "Go down by one screen.", Key.PageDown, KeyModifiers.None),
        Command("controls.start", "Go to the start", Moving, "Go to the first item or the start of a line.", Key.Home, KeyModifiers.None),
        Command("controls.end", "Go to the end", Moving, "Go to the last item or the end of a line.", Key.End, KeyModifiers.None),
        Command("controls.wordLeft", "Move a word left", Moving, "Go one word back in text.", Key.Left, KeyModifiers.Control),
        Command("controls.wordRight", "Move a word right", Moving, "Go one word forward in text.", Key.Right, KeyModifiers.Control),
        Command("controls.textStart", "Go to the start of the text", Moving, "Go to the very start of the text.", Key.Home, KeyModifiers.Control),
        Command("controls.textEnd", "Go to the end of the text", Moving, "Go to the very end of the text.", Key.End, KeyModifiers.Control),
        Command("controls.press", "Press or accept", Choosing, "Press the button, choose the item, or accept the dialog.", Key.Enter, KeyModifiers.None),
        Command("controls.toggle", "Tick, open or press", Choosing, "Tick a box, open a list, or press the control that has the keyboard.", Key.Space, KeyModifiers.None),
        Command("controls.cancel", "Close or cancel", Choosing, "Close the open list, menu or dialog.", Key.Escape, KeyModifiers.None),
        Command("controls.openList", "Open a list", Choosing, "Open the list of a drop-down box.", Key.Down, KeyModifiers.Alt),
        Command("controls.delete", "Delete forward", Editing, "Delete the letter after the caret, or remove the item.", Key.Delete, KeyModifiers.None),
        Command("controls.backspace", "Delete backward", Editing, "Delete the letter before the caret.", Key.Back, KeyModifiers.None),
        Command("controls.selectAll", "Select all", Editing, "Select all the text.", Key.A, KeyModifiers.Control),
        Command("controls.copy", "Copy", Editing, "Copy the selected text.", Key.C, KeyModifiers.Control),
        Command("controls.cut", "Cut", Editing, "Cut the selected text.", Key.X, KeyModifiers.Control),
        Command("controls.paste", "Paste", Editing, "Paste the copied text.", Key.V, KeyModifiers.Control),
        Command("controls.nextControl", "Next control", Switching, "Move the keyboard to the next control.", Key.Tab, KeyModifiers.None),
        Command("controls.previousControl", "Previous control", Switching, "Move the keyboard to the control before.", Key.Tab, KeyModifiers.Shift),
        Command("controls.nextTab", "Next tab", Switching, "Show the next tab.", Key.Tab, KeyModifiers.Control),
        Command("controls.previousTab", "Previous tab", Switching, "Show the tab before.", Key.Tab, KeyModifiers.Control | KeyModifiers.Shift),
        Command("controls.nextTabPage", "Next tab (page key)", Switching, "Show the next tab with the page key.", Key.PageDown, KeyModifiers.Control),
        Command("controls.previousTabPage", "Previous tab (page key)", Switching, "Show the tab before with the page key.", Key.PageUp, KeyModifiers.Control),
        Command("controls.closeTab", "Close tab", Switching, "Ask to close the tab shown, when it can be closed.", Key.W, KeyModifiers.Control),
        Command("controls.closeTabFunction", "Close tab (function key)", Switching, "Ask to close the tab shown with the function key, when it can be closed.", Key.F4, KeyModifiers.Control),
        Command("controls.contextMenu", "Open the context menu", Menus, "Open the menu of the control that has the keyboard.", Key.Menu, KeyModifiers.None),
        Command("controls.contextMenuShift", "Open the context menu (second way)", Menus, "Open the menu of the control that has the keyboard.", Key.F10, KeyModifiers.Shift),
        Command("controls.menuBar", "Open the menu bar", Menus, "Move the keyboard into the menu bar.", Key.F10, KeyModifiers.None),
        Command("controls.zoomIn", "Zoom in", Zoom, "Make a view larger.", Key.Plus, KeyModifiers.Control),
        Command("controls.zoomOut", "Zoom out", Zoom, "Make a view smaller.", Key.Minus, KeyModifiers.Control),
        Command("controls.zoomReset", "Actual size", Zoom, "Show a view at its own size.", Key.Digit0, KeyModifiers.Control),
    ];

    /// <summary>Makes a control command.</summary>
    /// <param name="id">The id.</param>
    /// <param name="label">The label.</param>
    /// <param name="category">The category.</param>
    /// <param name="description">The description.</param>
    /// <param name="key">The default key.</param>
    /// <param name="modifiers">The default modifiers.</param>
    /// <returns>The action.</returns>
    private static KeyAction Command(string id, string label, string category, string description, Key key, KeyModifiers modifiers) =>
        new(id, label, category, description, KeyScopes.Controls, [new(key, modifiers)]);
}
