// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.Versioning;
using HyperPresentation.Platform.MacOS.Cocoa;
using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.CocoaWindowRun;

/// <summary>
/// Gives the window menus and then does what a user does: opens a menu, so AppKit asks for its entries, and chooses entries, so AppKit
/// sends their actions to the receiving object.
/// </summary>
[SupportedOSPlatform("macos")]
internal static class MenuChecks
{
    /// <summary>The entries of the application menu: Hide, Hide Others, Show All, a separator and Quit.</summary>
    private const int ApplicationMenuEntries = 5;

    /// <summary>The place of Quit in the application menu.</summary>
    private const nint QuitIndex = 4;

    /// <summary>The entries of the first menu the app gives: three entries, a separator, a nested menu and an entry that does nothing.</summary>
    private const int FileMenuEntries = 6;

    /// <summary>The place of the nested menu among the first menu's entries.</summary>
    private const nint NestedIndex = 4;

    /// <summary>The place of the entry that does nothing among the first menu's entries.</summary>
    private const nint DoNothingIndex = 5;

    /// <summary>The place of the disabled entry among the first menu's entries.</summary>
    private const nint DisabledIndex = 2;

    /// <summary>The entries of the menu bar when the app gives two menus: the application menu and both.</summary>
    private const int TwoMenuBarEntries = 3;

    /// <summary>The entries of the menu bar when the app gives one menu.</summary>
    private const int OneMenuBarEntries = 2;

    /// <summary>A tag no entry has.</summary>
    private const nint StrayTag = 999;

    /// <summary>The words of the application menu.</summary>
    private static readonly NativeAppMenu Words = new("Hide", "Hide Others", "Show All", "Quit");

    /// <summary>Runs every menu step.</summary>
    /// <param name="report">Receives one line for each step.</param>
    /// <param name="window">The window.</param>
    /// <param name="log">The events the window reports.</param>
    /// <returns><see langword="true"/> when every step worked.</returns>
    internal static bool Run(TextWriter report, CocoaWindow window, WindowEventLog log)
    {
        var state = new MenuState(window, log, new());
        var worked = CheckReport.Step(report, "menu arguments", state, Arguments);
        worked &= CheckReport.Step(report, "menu bar", state, Bar);
        worked &= CheckReport.Step(report, "menu entries", state, Entries);
        worked &= CheckReport.Step(report, "menu stray calls", state, Stray);
        worked &= CheckReport.Step(report, "menu replaced", state, Replaced);
        worked &= CheckReport.Step(report, "menu quit", state, Quit);
        return worked;
    }

    /// <summary>Makes what the app gives for a menu's entries.</summary>
    /// <param name="index">The menu.</param>
    /// <param name="counts">Counts the entries chosen.</param>
    /// <returns>The entries.</returns>
    private static NativeMenuItem[] Build(int index, MenuCounts counts) => index == 0 ? FileEntries(counts) : [];

    /// <summary>Makes the entries of the first menu.</summary>
    /// <param name="counts">Counts the entries chosen.</param>
    /// <returns>The entries.</returns>
    private static NativeMenuItem[] FileEntries(MenuCounts counts) =>
        [
            new("Open", "Ctrl+O", true, false, false, [], () => counts.Opened++),
            new(string.Empty, null, true, false, true, [], null),
            new("Disabled", null, false, false, false, [], () => counts.Disabled++),
            new("Checked", "Alt+Shift+Delete", true, true, false, [], null),
            new("More", null, true, false, false, [new("Inner", null, true, false, false, [], () => counts.Inner++)], null),
            new("Nothing", null, true, false, false, [], null),
        ];

    /// <summary>Gets the main menu.</summary>
    /// <returns>The menu.</returns>
    private static nint MainMenu() =>
        NativeMethods.Send(NativeMethods.Send(NativeMethods.GetClass("NSApplication"), Selectors.SharedApplication), NativeMethods.Selector("mainMenu"));

    /// <summary>Gets the menu an item opens.</summary>
    /// <param name="menu">The menu the item is in.</param>
    /// <param name="index">The item's place.</param>
    /// <returns>The submenu.</returns>
    private static nint SubmenuAt(nint menu, nint index) =>
        NativeMethods.Send(NativeMethods.Send(menu, NativeMethods.Selector("itemAtIndex:"), index), NativeMethods.Selector("submenu"));

    /// <summary>Counts a menu's items.</summary>
    /// <param name="menu">The menu.</param>
    /// <returns>The count.</returns>
    private static nuint CountOf(nint menu) => NativeMethods.SendCount(menu, NativeMethods.Selector("numberOfItems"));

    /// <summary>Chooses an item as a click does.</summary>
    /// <param name="menu">The menu.</param>
    /// <param name="index">The item's place.</param>
    private static void Choose(nint menu, nint index) => NativeMethods.SendVoid(menu, NativeMethods.Selector("performActionForItemAtIndex:"), index);

    /// <summary>Opens a menu, which AppKit does by asking the menu's delegate to fill it.</summary>
    /// <param name="menu">The menu.</param>
    private static void Open(nint menu) =>
        NativeMethods.SendVoid(NativeMethods.Send(menu, NativeMethods.Selector("delegate")), Selectors.MenuNeedsUpdate, menu);

    /// <summary>Makes a call and tells whether it was refused for a missing argument.</summary>
    /// <param name="call">The call.</param>
    /// <returns><see langword="true"/> when it threw <see cref="ArgumentNullException"/>.</returns>
    private static bool Refuses(Action call)
    {
        try
        {
            call();
        }
        catch (ArgumentNullException)
        {
            return true;
        }

        return false;
    }

    /// <summary>Gives the window missing arguments, which it refuses.</summary>
    /// <param name="state">The window and what it shares.</param>
    /// <returns><see langword="true"/> when all three were refused.</returns>
    private static bool Arguments(MenuState state)
    {
        var window = state.Window;
        Func<int, NativeMenuItem[]> build = static _ => [];
        return Refuses(() => window.SetMenus(null!, build, Words))
            && Refuses(() => window.SetMenus([], null!, Words))
            && Refuses(() => window.SetMenus([], build, null!));
    }

    /// <summary>Gives the window its menus and checks the menu bar holds them.</summary>
    /// <param name="state">The window and what it shares.</param>
    /// <returns><see langword="true"/> when the bar holds the application menu and both of the app's menus.</returns>
    private static bool Bar(MenuState state)
    {
        var counts = state.Counts;
        state.Window.SetMenus(["File", "Edit"], index => Build(index, counts), Words);
        var main = MainMenu();
        return CountOf(main) == TwoMenuBarEntries && CountOf(SubmenuAt(main, 0)) == ApplicationMenuEntries;
    }

    /// <summary>Opens the first menu and chooses its entries, including the nested one and the ones that do nothing.</summary>
    /// <param name="state">The window and what it shares.</param>
    /// <returns><see langword="true"/> when the chosen entries ran their actions.</returns>
    private static bool Entries(MenuState state)
    {
        var file = SubmenuAt(MainMenu(), 1);
        Open(file);
        var filled = CountOf(file) == FileMenuEntries;
        Choose(file, 0);
        Choose(file, 1);
        Choose(file, DisabledIndex);
        Choose(file, DoNothingIndex);
        Choose(SubmenuAt(file, NestedIndex), 0);
        return filled && state.Counts.Opened == 1 && state.Counts.Inner == 1 && state.Counts.Disabled == 0;
    }

    /// <summary>Sends the receiving object calls it should ignore: a menu it did not make and an item whose tag is no entry's.</summary>
    /// <param name="state">The window and what it shares.</param>
    /// <returns><see langword="true"/> when the calls changed nothing.</returns>
    private static bool Stray(MenuState state)
    {
        var file = SubmenuAt(MainMenu(), 1);
        var target = NativeMethods.Send(file, NativeMethods.Selector("delegate"));
        var strangerMenu = NativeMethods.Send(NativeMethods.GetClass("NSMenu"), NativeMethods.Selector("new"));
        NativeMethods.SendVoid(target, Selectors.MenuNeedsUpdate, strangerMenu);
        NativeMethods.SendVoid(strangerMenu, Selectors.Release);
        var item = NativeMethods.Send(NativeMethods.GetClass("NSMenuItem"), NativeMethods.Selector("new"));
        NativeMethods.SendVoid(item, Selectors.SetTag, StrayTag);
        NativeMethods.SendVoid(target, Selectors.ItemChosen, item);
        NativeMethods.SendVoid(item, Selectors.Release);
        return state.Counts.Opened == 1;
    }

    /// <summary>Gives the window new menus, which replace the old ones.</summary>
    /// <param name="state">The window and what it shares.</param>
    /// <returns><see langword="true"/> when the bar holds the new menu.</returns>
    private static bool Replaced(MenuState state)
    {
        var counts = state.Counts;
        state.Window.SetMenus(["Only"], index => Build(index, counts), Words);
        return CountOf(MainMenu()) == OneMenuBarEntries;
    }

    /// <summary>Chooses Quit in the application menu, which asks the window to close.</summary>
    /// <param name="state">The window and what it shares.</param>
    /// <returns><see langword="true"/> when the window asked to close, once.</returns>
    private static bool Quit(MenuState state)
    {
        state.Log.Events.Clear();
        Choose(SubmenuAt(MainMenu(), 0), QuitIndex);
        state.Window.PumpEvents(1);
        return state.Log.Count(WindowEventKind.CloseRequested) == 1;
    }

    /// <summary>Counts how often each entry ran.</summary>
    private sealed class MenuCounts
    {
        /// <summary>Gets or sets how often Open ran.</summary>
        internal int Opened { get; set; }

        /// <summary>Gets or sets how often the nested entry ran.</summary>
        internal int Inner { get; set; }

        /// <summary>Gets or sets how often the disabled entry ran.</summary>
        internal int Disabled { get; set; }
    }

    /// <summary>What the menu steps share.</summary>
    /// <param name="Window">The window.</param>
    /// <param name="Log">The events the window reports.</param>
    /// <param name="Counts">Counts the entries chosen.</param>
    private sealed record MenuState(CocoaWindow Window, WindowEventLog Log, MenuCounts Counts);
}
