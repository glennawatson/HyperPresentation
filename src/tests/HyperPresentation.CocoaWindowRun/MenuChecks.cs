// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Platform.MacOS.Cocoa;
using HyperPresentation.Rendering.Metal.ObjectiveC;
using HyperPresentation.Testing;
using HyperPresentation.Testing.Cocoa;
using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.CocoaWindowRun;

/// <summary>
/// Gives the window menus and then does what a user does: opens a menu, so AppKit asks for its entries, and chooses entries, so AppKit
/// sends their actions to the receiving object.
/// </summary>
internal static class MenuChecks
{
    /// <summary>The entries of the application menu: About, a separator, Services, a separator, Hide, Hide Others, Show All, a separator and Quit.</summary>
    private const int ApplicationMenuEntries = 9;

    /// <summary>The place of Quit in the application menu.</summary>
    private const nint QuitIndex = 8;

    /// <summary>The place of About in the application menu.</summary>
    private const nint AboutIndex = 0;

    /// <summary>The place of Services in the application menu.</summary>
    private const nint ServicesIndex = 2;

    /// <summary>The entries of the Window menu: Minimize, Zoom, a separator and Bring All to Front.</summary>
    private const int WindowMenuEntries = 4;

    /// <summary>The key code of the O key.</summary>
    private const ushort LetterO = 31;

    /// <summary>The key code of the Z key, which no menu entry answers to.</summary>
    private const ushort LetterZ = 6;

    /// <summary>The entries of the first menu the app gives: three entries, a separator, a nested menu and an entry that does nothing.</summary>
    private const int FileMenuEntries = 6;

    /// <summary>The place of the nested menu among the first menu's entries.</summary>
    private const nint NestedIndex = 4;

    /// <summary>The place of the entry that does nothing among the first menu's entries.</summary>
    private const nint DoNothingIndex = 5;

    /// <summary>The place of the disabled entry among the first menu's entries.</summary>
    private const nint DisabledIndex = 2;

    /// <summary>The entries of the menu bar when the app gives two menus: the application menu, both, and the Window menu.</summary>
    private const int TwoMenuBarEntries = 4;

    /// <summary>The entries of the menu bar when the app gives one menu.</summary>
    private const int OneMenuBarEntries = 3;

    /// <summary>A tag no entry has.</summary>
    private const nint StrayTag = 999;

    /// <summary>The words of the application menu.</summary>
    private static readonly NativeAppMenu Words = new("Hide", "Hide Others", "Show All", "Quit");

    /// <summary>Runs every menu step.</summary>
    /// <param name="report">Receives one line for each step.</param>
    /// <param name="window">The window.</param>
    /// <param name="log">The events the window reports.</param>
    /// <returns><see langword="true"/> when every step worked.</returns>
    internal static bool Run(TextWriter report, CocoaWindow window, WindowLog log)
    {
        var state = new MenuState(window, log, new());
        var worked = CheckReport.Step(report, "menu arguments", state, Arguments);
        worked &= CheckReport.Step(report, "menu bar", state, Bar);
        worked &= CheckReport.Step(report, "menu entries", state, Entries);
        worked &= CheckReport.Step(report, "menu standard entries", state, StandardEntries);
        worked &= CheckReport.Step(report, "menu key equivalents", state, KeyEquivalents);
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
    private static NSMenu MainMenu() => NSApplication.SharedApplication.MainMenu!;

    /// <summary>Gets the menu an item opens.</summary>
    /// <param name="menu">The menu the item is in.</param>
    /// <param name="index">The item's place.</param>
    /// <returns>The submenu.</returns>
    private static NSMenu SubmenuAt(NSMenu menu, nint index) => menu.ItemAt(index).Submenu!;

    /// <summary>Counts a menu's items.</summary>
    /// <param name="menu">The menu.</param>
    /// <returns>The count.</returns>
    private static nint CountOf(NSMenu menu) => menu.Count;

    /// <summary>Chooses an item as a click does.</summary>
    /// <param name="menu">The menu.</param>
    /// <param name="index">The item's place.</param>
    private static void Choose(NSMenu menu, nint index) => menu.PerformActionForItem(index);

    /// <summary>Opens a menu, which AppKit does by asking the menu's delegate to fill it.</summary>
    /// <param name="menu">The menu.</param>
    private static void Open(NSMenu menu) => CocoaMenuTarget.MenuNeedsUpdate(TargetOf(menu), ObjectOf(menu));

    /// <summary>Gets the object that receives a menu's delegate calls and its items' actions, an instance of a class made at run time that the bindings have no type for.</summary>
    /// <param name="menu">One of the app's menus.</param>
    /// <returns>The receiving object.</returns>
    private static ObjectiveCObject TargetOf(NSMenu menu) => ObjectiveCMessages.Send(ObjectOf(menu), ObjectiveCSelector.Register("delegate"u8));

    /// <summary>Gets the object behind a binding.</summary>
    /// <param name="value">The binding.</param>
    /// <returns>The object.</returns>
    private static ObjectiveCObject ObjectOf(INativeObject value) => value.Object;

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

    /// <summary>Checks the standard entries: the application knows its Services and Window menus, and each standard entry is there and enabled.</summary>
    /// <param name="state">The window and what it shares.</param>
    /// <returns><see langword="true"/> when the menus are the ones the application uses and the entries are in place.</returns>
    private static bool StandardEntries(MenuState state)
    {
        var main = MainMenu();
        var application = SubmenuAt(main, 0);
        var windowMenu = SubmenuAt(main, CountOf(main) - 1);
        var shared = NSApplication.SharedApplication.Object;

        // The application's own Services and Window menus are the ones on the bar, which is how AppKit knows to fill them.
        var known = ObjectiveCMessages.Send(shared, ObjectiveCSelector.Register("servicesMenu"u8)) == ObjectOf(SubmenuAt(application, ServicesIndex))
            && ObjectiveCMessages.Send(shared, ObjectiveCSelector.Register("windowsMenu"u8)) == ObjectOf(windowMenu);
        var enabled = ObjectiveCMessages.SendBoolean(ObjectOf(application.ItemAt(AboutIndex)), ObjectiveCSelector.Register("isEnabled"u8));
        return known && enabled && CountOf(windowMenu) >= WindowMenuEntries;
    }

    /// <summary>Posts Command and O, which the menu bar takes to run Open, and a key no entry answers to, which reaches the app.</summary>
    /// <param name="state">The window and what it shares.</param>
    /// <returns><see langword="true"/> when Open ran once more and was not reported as a key, and the other key was.</returns>
    private static bool KeyEquivalents(MenuState state)
    {
        var window = state.Window;
        var before = state.Counts.Opened;
        state.Log.Reports.Clear();
        PostKey(window, LetterO, "o");
        var taken = state.Counts.Opened == before + 1 && state.Log.Count(nameof(IPlatformWindow.KeyDown)) == 0;
        PostKey(window, LetterZ, "z");
        return taken && state.Counts.Opened == before + 1 && state.Log.Count(nameof(IPlatformWindow.KeyDown)) == 1;
    }

    /// <summary>Posts a Command key press and lets the window read it.</summary>
    /// <param name="window">The window.</param>
    /// <param name="code">The key code.</param>
    /// <param name="typed">The characters the key types.</param>
    private static void PostKey(CocoaWindow window, ushort code, string typed)
    {
        NSApplication.SharedApplication.PostEvent(NSEvent.KeyEvent(NSEventType.KeyDown, CGPoint.Empty, NSEventModifierMask.CommandKeyMask, (nint)window.NativeHandle, typed, code));
        window.PumpEvents(1);
    }

    /// <summary>Sends the receiving object calls it should ignore: a menu it did not make and an item whose tag is no entry's.</summary>
    /// <param name="state">The window and what it shares.</param>
    /// <returns><see langword="true"/> when the calls changed nothing.</returns>
    private static bool Stray(MenuState state)
    {
        var file = SubmenuAt(MainMenu(), 1);
        var target = TargetOf(file);
        var before = state.Counts.Opened;
        using var strangerMenu = new NSMenu();
        CocoaMenuTarget.MenuNeedsUpdate(target, ObjectOf(strangerMenu));
        using var item = new NSMenuItem(StrayTag);
        CocoaMenuTarget.ItemChosen(target, ObjectOf(item));
        return state.Counts.Opened == before && CocoaMenuTarget.ActionsOf(target) is not null;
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
        state.Log.Reports.Clear();
        Choose(SubmenuAt(MainMenu(), 0), QuitIndex);
        state.Window.PumpEvents(1);
        return state.Log.Count(nameof(IPlatformWindow.CloseRequested)) == 1;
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
    private sealed record MenuState(CocoaWindow Window, WindowLog Log, MenuCounts Counts);
}
