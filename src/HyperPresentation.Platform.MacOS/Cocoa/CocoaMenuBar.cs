// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.ExceptionServices;
using System.Runtime.Versioning;
using HyperPresentation.Rendering.Metal.ObjectiveC;
using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Platform.MacOS.Cocoa;

/// <summary>
/// The menu bar macOS draws at the top of the screen: the application menu, then the app's menus. Each of the app's menus
/// is filled again just before it opens, so its entries follow what the document allows. A <see cref="CocoaMenuTarget"/> receives
/// the menus' delegate calls and the items' actions and hands them to this object. Every menu and item is made with <c>alloc</c> and
/// an initializer, so this owns it until the menu it goes in has taken its own hold, and gives its hold back then.
/// </summary>
[DebuggerDisplay("CocoaMenuBar: {_menus.Count} menus")]
[SupportedOSPlatform("macos26.0")]
public sealed class CocoaMenuBar : IDisposable
{
    /// <summary>The <c>NSControlStateValueOn</c> state of a checked item.</summary>
    private const nint StateOn = 1;

    /// <summary>The <c>NSControlStateValueOff</c> state of an item that is not checked.</summary>
    private const nint StateOff = 0;

    /// <summary>Takes and gives back holds.</summary>
    private readonly ObjectiveCRuntimeHolds _holds = new();

    /// <summary>The menus the app fills, by the address of each menu, with their place on the bar.</summary>
    private readonly Dictionary<nint, int> _menus = [];

    /// <summary>What each item of the menu open now does, by the item's tag.</summary>
    private readonly List<Action?> _actions = [];

    /// <summary>Asks the window to close, as Quit does.</summary>
    private readonly Action _quit;

    /// <summary>The object that receives the menus' calls, or <see langword="null"/> before the menus are set.</summary>
    private CocoaMenuTarget? _target;

    /// <summary>The main menu, or <see langword="null"/> before the menus are set.</summary>
    private ObjectiveCReference? _mainMenu;

    /// <summary>Makes each menu's entries.</summary>
    private Func<int, NativeMenuItem[]> _build = static _ => [];

    /// <summary>
    /// The first exception a menu call threw, kept to be thrown from the event pump: an exception cannot leave a call AppKit made,
    /// because AppKit's native frames are on the stack below it.
    /// </summary>
    private ExceptionDispatchInfo? _failure;

    /// <summary>Initializes a new instance of the <see cref="CocoaMenuBar"/> class.</summary>
    /// <param name="quit">Asks the window to close, asking first about unsaved changes.</param>
    public CocoaMenuBar(Action quit) => _quit = quit;

    /// <summary>Gets the main menu, or none before the menus are set.</summary>
    public ObjectiveCObject MainMenu => ObjectiveCReference.ObjectOf(_mainMenu);

    /// <summary>Gets the name of the menu item class.</summary>
    private static ReadOnlySpan<byte> MenuItemClass => "NSMenuItem"u8;

    /// <inheritdoc/>
    public void Dispose()
    {
        _mainMenu?.Dispose();
        _mainMenu = null;
        _target?.Dispose();
        _target = null;
    }

    /// <summary>Shows the application menu and the app's menus on the menu bar.</summary>
    /// <param name="application">The application object.</param>
    /// <param name="titles">The app's menus' names.</param>
    /// <param name="build">Makes each menu's entries.</param>
    /// <param name="words">The words of the application menu.</param>
    public void Show(ObjectiveCObject application, IReadOnlyList<string> titles, Func<int, NativeMenuItem[]> build, NativeAppMenu words)
    {
        ArgumentNullException.ThrowIfNull(titles);
        ArgumentNullException.ThrowIfNull(build);
        ArgumentNullException.ThrowIfNull(words);
        using var pool = AutoreleasePoolScope.Push();
        _build = build;
        _target ??= new(_holds, new(Fill, Choose, Quit, Keep));
        var mainMenu = NewMenu(string.Empty);
        using (var applicationMenu = ApplicationMenu(application, words, _target.Object))
        {
            AddSubmenu(mainMenu.Object, applicationMenu.Object);
        }

        _menus.Clear();
        for (var i = 0; i < titles.Count; i++)
        {
            using var menu = NewMenu(titles[i]);
            ObjectiveCMessages.SendVoid(menu.Object, CocoaSelectors.SetDelegate, _target.Object);
            _menus[menu.Object.ToPointer()] = i;
            AddSubmenu(mainMenu.Object, menu.Object);
        }

        using (var windowMenu = WindowMenu(application, words))
        {
            AddSubmenu(mainMenu.Object, windowMenu.Object);
        }

        ObjectiveCMessages.SendVoid(application, CocoaSelectors.SetMainMenu, mainMenu.Object);
        _mainMenu?.Dispose();
        _mainMenu = mainMenu;
    }

    /// <summary>Puts these menus back on the menu bar when another window's menus replaced them, as when the user returns to this window.</summary>
    /// <param name="application">The application object.</param>
    public void Restore(ObjectiveCObject application)
    {
        if (_mainMenu is { } mainMenu && ObjectiveCMessages.Send(application, CocoaSelectors.MainMenu) != mainMenu.Object)
        {
            ObjectiveCMessages.SendVoid(application, CocoaSelectors.SetMainMenu, mainMenu.Object);
        }
    }

    /// <summary>Fills one of the app's menus with its entries as they are now.</summary>
    /// <param name="menu">The menu.</param>
    public void Fill(ObjectiveCObject menu)
    {
        if (!_menus.TryGetValue(menu.ToPointer(), out var index))
        {
            return;
        }

        using var pool = AutoreleasePoolScope.Push();

        // Only one menu is open at a time, so the actions of the menus filled before are no longer needed.
        _actions.Clear();
        ObjectiveCMessages.SendVoid(menu, CocoaSelectors.RemoveAllItems);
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

    /// <summary>Keeps an exception a menu call threw; only the first is kept, as the ones after it are most likely its consequences.</summary>
    /// <param name="failure">The exception.</param>
    public void Keep(Exception failure)
    {
        ArgumentNullException.ThrowIfNull(failure);
        _failure ??= ExceptionDispatchInfo.Capture(failure);
    }

    /// <summary>Throws the exception a menu call kept, once, with its original stack trace; the window calls it after AppKit returns.</summary>
    public void ThrowKeptFailure()
    {
        if (_failure is not { } failure)
        {
            return;
        }

        _failure = null;
        failure.Throw();
    }

    /// <summary>Adds a separator line, an autoreleased item the menu takes its own hold on.</summary>
    /// <param name="menu">The menu.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void AddSeparator(ObjectiveCObject menu) =>
        ObjectiveCMessages.SendVoid(menu, CocoaSelectors.AddItem, ObjectiveCMessages.Send(CocoaFrameworks.Class(MenuItemClass).AsObject, CocoaSelectors.SeparatorItem));

    /// <summary>Adds a menu to another as an item that opens it.</summary>
    /// <param name="parent">The menu it goes in.</param>
    /// <param name="menu">The menu.</param>
    private void AddSubmenu(ObjectiveCObject parent, ObjectiveCObject menu)
    {
        using var item = New(CocoaFrameworks.Class(MenuItemClass));
        ObjectiveCMessages.SendVoid(item.Object, CocoaSelectors.SetSubmenu, menu);
        ObjectiveCMessages.SendVoid(parent, CocoaSelectors.AddItem, item.Object);
    }

    /// <summary>Makes an empty menu whose items are enabled as the app says rather than by AppKit.</summary>
    /// <param name="title">The menu's name.</param>
    /// <returns>The menu, which the caller owns.</returns>
    private ObjectiveCReference NewMenu(string title)
    {
        var allocated = ObjectiveCMessages.Send(CocoaFrameworks.Class("NSMenu"u8).AsObject, CocoaSelectors.Alloc);
        var menu = Made(FoundationStrings.Send(_holds, allocated, CocoaSelectors.InitWithTitle, title), "menu");
        ObjectiveCMessages.SendVoid(menu.Object, CocoaSelectors.SetAutoenablesItems, false);
        return menu;
    }

    /// <summary>Makes a menu item.</summary>
    /// <param name="title">Its words.</param>
    /// <param name="action">The selector it sends.</param>
    /// <param name="shortcut">The shortcut it shows.</param>
    /// <returns>The item, which the caller owns.</returns>
    private ObjectiveCReference NewItem(string title, ObjectiveCSelector action, in CocoaShortcut shortcut)
    {
        using var words = FoundationStrings.Create(_holds, title);
        using var key = FoundationStrings.Create(_holds, shortcut.Key);
        var allocated = ObjectiveCMessages.Send(CocoaFrameworks.Class(MenuItemClass).AsObject, CocoaSelectors.Alloc);
        var item = Made(ObjectiveCMessages.Send(allocated, CocoaSelectors.InitMenuItem, ObjectiveCReference.ObjectOf(words), action, ObjectiveCReference.ObjectOf(key)), "menu item");
        ObjectiveCMessages.SendVoid(item.Object, CocoaSelectors.SetKeyEquivalentModifierMask, (nuint)shortcut.Modifiers);
        return item;
    }

    /// <summary>
    /// Makes the application menu as the macOS Human Interface Guidelines lay it out: about, the services other applications offer,
    /// hide, hide others, show all and quit.
    /// </summary>
    /// <param name="application">The application object, which the about, hide and show items send to.</param>
    /// <param name="words">Its words.</param>
    /// <param name="target">The object the Quit item sends to.</param>
    /// <returns>The menu, which the caller owns.</returns>
    private ObjectiveCReference ApplicationMenu(ObjectiveCObject application, NativeAppMenu words, ObjectiveCObject target)
    {
        var menu = NewMenu(string.Empty);
        AddItem(menu.Object, words.About, CocoaSelectors.OrderFrontStandardAboutPanel, application);
        AddSeparator(menu.Object);

        // AppKit fills the Services menu with what other applications offer once the application knows which menu it is.
        using (var services = NewMenu(words.Services))
        {
            AddSubmenu(menu.Object, services.Object);
            ObjectiveCMessages.SendVoid(application, CocoaSelectors.SetServicesMenu, services.Object);
        }

        AddSeparator(menu.Object);
        AddItem(menu.Object, words.Hide, CocoaSelectors.Hide, application);
        AddItem(menu.Object, words.HideOthers, CocoaSelectors.HideOtherApplications, application);
        AddItem(menu.Object, words.ShowAll, CocoaSelectors.UnhideAllApplications, application);
        AddSeparator(menu.Object);

        // Command and Q is a key equivalent of this item, which the window offers the menu bar first, so the item runs it.
        using var quit = NewItem(words.Quit, CocoaSelectors.QuitChosen, new("q", CocoaShortcut.From("Ctrl+Q").Modifiers));
        ObjectiveCMessages.SendVoid(quit.Object, CocoaSelectors.SetTarget, target);
        ObjectiveCMessages.SendVoid(menu.Object, CocoaSelectors.AddItem, quit.Object);
        return menu;
    }

    /// <summary>
    /// Makes the Window menu: minimize, zoom and bring all to front. Minimize and zoom have no target, so they reach the key window
    /// through the responder chain; AppKit adds the open windows to the menu once the application knows which menu it is.
    /// </summary>
    /// <param name="application">The application object, which the bring all to front item sends to.</param>
    /// <param name="words">Its words.</param>
    /// <returns>The menu, which the caller owns.</returns>
    private ObjectiveCReference WindowMenu(ObjectiveCObject application, NativeAppMenu words)
    {
        var menu = NewMenu(words.Window);
        AddResponderItem(menu.Object, words.Minimize, CocoaSelectors.PerformMiniaturize, new("m", CocoaShortcut.From("Ctrl+M").Modifiers));
        AddResponderItem(menu.Object, words.Zoom, CocoaSelectors.PerformZoom, CocoaShortcut.None);
        AddSeparator(menu.Object);
        AddItem(menu.Object, words.BringAllToFront, CocoaSelectors.ArrangeInFront, application);
        ObjectiveCMessages.SendVoid(application, CocoaSelectors.SetWindowsMenu, menu.Object);
        return menu;
    }

    /// <summary>Adds an item that sends to whichever object in the responder chain answers it.</summary>
    /// <param name="menu">The menu.</param>
    /// <param name="title">The item's words.</param>
    /// <param name="action">The selector it sends.</param>
    /// <param name="shortcut">The shortcut it shows and answers to.</param>
    private void AddResponderItem(ObjectiveCObject menu, string title, ObjectiveCSelector action, in CocoaShortcut shortcut)
    {
        using var item = NewItem(title, action, shortcut);
        ObjectiveCMessages.SendVoid(menu, CocoaSelectors.AddItem, item.Object);
    }

    /// <summary>Adds an item with no shortcut that sends to a target.</summary>
    /// <param name="menu">The menu.</param>
    /// <param name="title">The item's words.</param>
    /// <param name="action">The selector it sends.</param>
    /// <param name="target">The object it sends to.</param>
    private void AddItem(ObjectiveCObject menu, string title, ObjectiveCSelector action, ObjectiveCObject target)
    {
        using var item = NewItem(title, action, CocoaShortcut.None);
        ObjectiveCMessages.SendVoid(item.Object, CocoaSelectors.SetTarget, target);
        ObjectiveCMessages.SendVoid(menu, CocoaSelectors.AddItem, item.Object);
    }

    /// <summary>Adds entries to a menu, with a menu of its own for each entry that has entries.</summary>
    /// <param name="menu">The menu.</param>
    /// <param name="items">The entries.</param>
    private void AddItems(ObjectiveCObject menu, NativeMenuItem[] items)
    {
        foreach (var entry in items)
        {
            if (entry.IsSeparator)
            {
                AddSeparator(menu);
                continue;
            }

            using var item = NewItem(entry.Title, CocoaSelectors.ItemChosen, CocoaShortcut.From(entry.Shortcut));
            var made = item.Object;
            ObjectiveCMessages.SendVoid(made, CocoaSelectors.SetTarget, _target?.Object ?? ObjectiveCObject.None);
            ObjectiveCMessages.SendVoid(made, CocoaSelectors.SetTag, (nint)_actions.Count);
            _actions.Add(entry.Run);
            ObjectiveCMessages.SendVoid(made, CocoaSelectors.SetEnabled, entry.IsEnabled);
            ObjectiveCMessages.SendVoid(made, CocoaSelectors.SetState, entry.IsChecked ? StateOn : StateOff);
            if (entry.Children.Length > 0)
            {
                using var submenu = NewMenu(entry.Title);
                AddItems(submenu.Object, entry.Children);
                ObjectiveCMessages.SendVoid(made, CocoaSelectors.SetSubmenu, submenu.Object);
            }

            ObjectiveCMessages.SendVoid(menu, CocoaSelectors.AddItem, made);
        }
    }

    /// <summary>Makes an object with <c>alloc</c> and <c>init</c>.</summary>
    /// <param name="type">The class.</param>
    /// <returns>The object, which the caller owns.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private ObjectiveCReference New(ObjectiveCClass type) =>
        Made(ObjectiveCMessages.Send(ObjectiveCMessages.Send(type.AsObject, CocoaSelectors.Alloc), CocoaSelectors.Init), "menu item");

    /// <summary>Takes over the hold an initializer gave.</summary>
    /// <param name="made">The object, or none.</param>
    /// <param name="what">What was made, for the message.</param>
    /// <returns>The reference.</returns>
    /// <exception cref="InvalidOperationException">AppKit made nothing.</exception>
    private ObjectiveCReference Made(ObjectiveCObject made, string what) =>
        ObjectiveCReference.Adopt(_holds, made.ToPointer()) ?? throw new InvalidOperationException($"AppKit made no {what}.");
}
