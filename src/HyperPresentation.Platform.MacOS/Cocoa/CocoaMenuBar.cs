// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;
using AppKit;
using HyperPresentation.Windowing.Windows;
using ObjCRuntime;

namespace HyperPresentation.Platform.MacOS.Cocoa;

/// <summary>
/// The menu bar macOS draws at the top of the screen: the application menu, then the app's menus. Each of the app's menus
/// is filled again just before it opens, so its entries follow what the document allows. A <see cref="CocoaMenuTarget"/> receives
/// the menus' delegate calls and the items' actions and hands them to this object.
/// </summary>
[DebuggerDisplay("CocoaMenuBar: {_menus.Count} menus")]
public sealed class CocoaMenuBar : IDisposable
{
    /// <summary>The selector an app item sends.</summary>
    private static readonly Selector ItemChosen = new("itemChosen:");

    /// <summary>The selector the Quit item sends.</summary>
    private static readonly Selector QuitChosen = new("quitChosen:");

    /// <summary>The menus the app fills, by their place on the bar.</summary>
    private readonly Dictionary<NSMenu, int> _menus = [];

    /// <summary>What each item of the menu open now does, by the item's tag.</summary>
    private readonly List<Action?> _actions = [];

    /// <summary>Asks the window to close, as Quit does.</summary>
    private readonly Action _quit;

    /// <summary>The object that receives the menus' calls, or <see langword="null"/> before the menus are set.</summary>
    private CocoaMenuTarget? _target;

    /// <summary>The main menu, or <see langword="null"/> before the menus are set.</summary>
    private NSMenu? _mainMenu;

    /// <summary>Makes each menu's entries.</summary>
    private Func<int, NativeMenuItem[]> _build = static _ => [];

    /// <summary>Initializes a new instance of the <see cref="CocoaMenuBar"/> class.</summary>
    /// <param name="quit">Asks the window to close, asking first about unsaved changes.</param>
    public CocoaMenuBar(Action quit) => _quit = quit;

    /// <inheritdoc/>
    public void Dispose()
    {
        _mainMenu?.Dispose();
        _mainMenu = null;
        _target?.Detach();
        _target?.Dispose();
        _target = null;
    }

    /// <summary>Shows the application menu and the app's menus on the menu bar.</summary>
    /// <param name="application">The application object.</param>
    /// <param name="titles">The app's menus' names.</param>
    /// <param name="build">Makes each menu's entries.</param>
    /// <param name="words">The words of the application menu.</param>
    public void Show(NSApplication application, IReadOnlyList<string> titles, Func<int, NativeMenuItem[]> build, NativeAppMenu words)
    {
        _build = build;
        _target ??= new(new(Fill, Choose, Quit));
        var mainMenu = NewMenu(string.Empty);
        AddSubmenu(mainMenu, ApplicationMenu(words, _target));
        _menus.Clear();
        for (var i = 0; i < titles.Count; i++)
        {
            var menu = NewMenu(titles[i]);
            menu.Delegate = _target;
            _menus[menu] = i;
            AddSubmenu(mainMenu, menu);
        }

        application.MainMenu = mainMenu;
        _mainMenu?.Dispose();
        _mainMenu = mainMenu;
    }

    /// <summary>Puts these menus back on the menu bar when another window's menus replaced them, as when the user returns to this window.</summary>
    /// <param name="application">The application object.</param>
    public void Restore(NSApplication application)
    {
        if (_mainMenu is { } mainMenu && application.MainMenu?.Handle != mainMenu.Handle)
        {
            application.MainMenu = mainMenu;
        }
    }

    /// <summary>Fills one of the app's menus with its entries as they are now.</summary>
    /// <param name="menu">The menu.</param>
    public void Fill(NSMenu menu)
    {
        if (!_menus.TryGetValue(menu, out var index))
        {
            return;
        }

        // Only one menu is open at a time, so the actions of the menus filled before are no longer needed.
        _actions.Clear();
        menu.RemoveAllItems();
        AddItems(menu, _build(index));
    }

    /// <summary>Runs the action of a chosen item.</summary>
    /// <param name="tag">The item's tag, its place in the actions.</param>
    public void Choose(nint tag)
    {
        if ((ulong)tag < (ulong)_actions.Count)
        {
            _actions[(int)tag]?.Invoke();
        }
    }

    /// <summary>Asks the window to close, as Quit does.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Quit() => _quit();

    /// <summary>Makes an empty menu whose items are enabled as the app says rather than by AppKit.</summary>
    /// <param name="title">The menu's name.</param>
    /// <returns>The menu.</returns>
    private static NSMenu NewMenu(string title) => new(title) { AutoEnablesItems = false };

    /// <summary>Adds a menu to another as an item that opens it.</summary>
    /// <param name="parent">The menu it goes in.</param>
    /// <param name="menu">The menu.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void AddSubmenu(NSMenu parent, NSMenu menu) => parent.AddItem(new NSMenuItem { Submenu = menu });

    /// <summary>Makes a menu item.</summary>
    /// <param name="title">Its words.</param>
    /// <param name="action">The selector it sends.</param>
    /// <param name="shortcut">The shortcut it shows.</param>
    /// <returns>The item.</returns>
    private static NSMenuItem NewItem(string title, Selector action, in CocoaShortcut shortcut) =>
        new(title, action, shortcut.Key) { KeyEquivalentModifierMask = (NSEventModifierMask)shortcut.Modifiers };

    /// <summary>Makes the application menu: hide, hide others, show all and quit.</summary>
    /// <param name="words">Its words.</param>
    /// <param name="target">The object the Quit item sends to.</param>
    /// <returns>The menu.</returns>
    private static NSMenu ApplicationMenu(NativeAppMenu words, CocoaMenuTarget target)
    {
        var menu = NewMenu(string.Empty);
        var application = NSApplication.SharedApplication;
        menu.AddItem(new(words.Hide, new Selector("hide:"), string.Empty) { Target = application });
        menu.AddItem(new(words.HideOthers, new Selector("hideOtherApplications:"), string.Empty) { Target = application });
        menu.AddItem(new(words.ShowAll, new Selector("unhideAllApplications:"), string.Empty) { Target = application });
        menu.AddItem(NSMenuItem.SeparatorItem);

        // Command and Q reaches the app as a key, which asks to close the window, so the item only shows it.
        var quit = NewItem(words.Quit, QuitChosen, new("q", CocoaShortcut.From("Ctrl+Q").Modifiers));
        quit.Target = target;
        menu.AddItem(quit);
        return menu;
    }

    /// <summary>Adds entries to a menu, with a menu of its own for each entry that has entries.</summary>
    /// <param name="menu">The menu.</param>
    /// <param name="items">The entries.</param>
    private void AddItems(NSMenu menu, NativeMenuItem[] items)
    {
        foreach (var entry in items)
        {
            if (entry.IsSeparator)
            {
                menu.AddItem(NSMenuItem.SeparatorItem);
                continue;
            }

            var item = NewItem(entry.Title, ItemChosen, CocoaShortcut.From(entry.Shortcut));
            item.Target = _target;
            item.Tag = _actions.Count;
            _actions.Add(entry.Run);
            item.Enabled = entry.IsEnabled;
            item.State = entry.IsChecked ? NSCellStateValue.On : NSCellStateValue.Off;
            if (entry.Children.Length > 0)
            {
                var submenu = NewMenu(entry.Title);
                AddItems(submenu, entry.Children);
                item.Submenu = submenu;
            }

            menu.AddItem(item);
        }
    }
}
