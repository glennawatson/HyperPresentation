// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Core.Accessibility;
using HyperPresentation.Core.Input;
using HyperPresentation.Platform.MacOS.Cocoa;
using HyperPresentation.Rendering.Metal.ObjectiveC;
using HyperPresentation.Testing;
using HyperPresentation.Testing.Cocoa;
using HyperPresentation.Windowing.Windows;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.Platform.MacOS.Tests;

/// <summary>Fuzz tests of the macOS members that work on Objective-C objects, run on the main thread.</summary>
public sealed class CocoaObjectsFuzzTests
{
    /// <summary>The longest generated name.</summary>
    private const int Longest = 12;

    /// <summary>The call that follows a screen reader that is off.</summary>
    private const int WithoutReader = 2;

    /// <summary>The most menu items built.</summary>
    private const int MostItems = 5;

    /// <summary>The largest side of a generated view.</summary>
    private const int LargestSide = 2000;

    /// <summary>A generator of plain names.</summary>
    private static readonly Gen<string> Name = Gen.String[Gen.Char['a', 'z'], 1, Longest];

    /// <summary>Verifies a framework class or constant that does not exist is refused, and ones that do are found.</summary>
    [Test]
    public void Frameworks_UnknownNames_AreRefused() =>
        Name.Sample(
            static name =>
            {
                CocoaFrameworks.Load();
                var missing = $"HyperPresentationNoSuch{name}";
                return Refused(() => CocoaFrameworks.Class(System.Text.Encoding.UTF8.GetBytes(missing)))
                    && Refused(() => CocoaFrameworks.FoundationConstant(missing))
                    && Refused(() => CocoaFrameworks.AppKitConstant(missing))
                    && !CocoaFrameworks.Class("NSObject"u8).IsNone
                    && !CocoaFrameworks.FoundationConstant("NSDefaultRunLoopMode").IsNone
                    && !CocoaFrameworks.AppKitConstant("NSAccessibilityTextAreaRole").IsNone;
            },
            iter: FuzzCounts.CostlyIterations,
            threads: 1);

    /// <summary>Verifies an array holds as many objects as it is given, and a retain with its release leaves a string whole.</summary>
    [Test]
    public void Arrays_AndRetains_KeepTheirObjects() =>
        Gen.Select(FuzzValues.Text, Gen.Int[0, Longest], static (text, count) => new Copies(text ?? string.Empty, count))
            .Sample(
                static copies =>
                {
                    CocoaFrameworks.Load();
                    var holds = new CoreFoundationReleaser();
                    using var made = FoundationStrings.Create(holds, copies.Text);
                    var value = ObjectiveCReference.ObjectOf(made);
                    var objects = new nint[copies.Count];
                    Array.Fill(objects, value.ToPointer());
                    var array = CocoaArrays.Of(objects);
                    holds.Retain(value.ToPointer());
                    holds.Release(value.ToPointer());
                    return ObjectiveCMessages.SendUnsigned(array, CocoaSelectors.Count) == (ulong)copies.Count
                        && FoundationStrings.Read(value) == copies.Text;
                },
                iter: FuzzCounts.CostlyIterations,
                threads: 1);

    /// <summary>Verifies an extension list holds the end of every pattern, or nothing when a pattern allows any file, and paths read back.</summary>
    [Test]
    public void FilePanel_PatternsAndPaths_Agree()
    {
        var pattern = Gen.Select(Gen.OneOf("*", "*.", "report.", string.Empty), Gen.OneOf("*", "pdf", "txt", string.Empty), static (start, end) => start + end);
        Gen.Select(pattern.Array[0, 4], Name.Array[0, 4], static (patterns, names) => new Panel(patterns, names))
            .Sample(
                static panel =>
                {
                    CocoaFrameworks.Load();
                    var extensions = CocoaFilePanel.ExtensionsOf([new("Files", panel.Patterns)]);
                    var open = Array.Exists(panel.Patterns, static found => !found.Contains('.') || found.EndsWith('.') || found.EndsWith(".*", StringComparison.Ordinal));
                    var urls = Array.ConvertAll(panel.Names, static name => NSUrl.CreateFileUrl($"/tmp/{name}"));
                    var paths = CocoaFilePanel.PathsOf(CocoaArrays.Of(Array.ConvertAll(urls, static url => url.Object.ToPointer())));
                    var matches = paths.SequenceEqual(panel.Names.Select(static name => $"/tmp/{name}"))
                        && (urls.Length == 0 || CocoaFilePanel.PathOf(urls[0].Object) == paths[0]);
                    Array.ForEach(urls, static url => url.Dispose());
                    return matches
                        && extensions.Count == (open ? 0 : panel.Patterns.Length)
                        && Threw<IOException>(static () => CocoaFilePanel.PathOf(ObjectiveCObject.None))
                        && Threw<ArgumentNullException>(static () => CocoaFilePanel.Choose(null!))
                        && Threw<ArgumentNullException>(static () => CocoaAlert.Show(null!));
                },
                iter: FuzzCounts.CostlyIterations,
                threads: 1);
    }

    /// <summary>Verifies files and picture bytes put on the pasteboard come back.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public Task Pasteboard_GivesBackWhatItWasGiven() =>
        Gen.Select(Name.Array[1, 3], Gen.Byte.Array[1, 64], static (names, bytes) => new Paste(names, bytes))
            .SampleAsync(
                static paste => MainThread.RunAsync(() =>
                {
                    CocoaFrameworks.Load();
                    var holds = new ObjectiveCRuntimeHolds();
                    var paths = Array.ConvertAll(paste.Names, static name => $"/tmp/{name}");
                    var urls = CocoaPasteboard.FileUrls(holds, paths);
                    return !CocoaPasteboard.General().IsNone
                        && urls.Length == paths.Length
                        && !CocoaPasteboard.SetFiles(holds, [])
                        && CocoaPasteboard.SetFiles(holds, paths)
                        && CocoaPasteboard.GetFiles(holds) is { } files
                        && files.SequenceEqual(paths)
                        && CocoaPasteboard.SetPng(holds, paste.Bytes)
                        && CocoaPasteboard.GetPicture(holds) is { } picture
                        && picture.AsSpan().SequenceEqual(paste.Bytes)
                        && CocoaPasteboard.GetFiles(holds) is null;
                }),
                iter: FuzzCounts.CostlyIterations,
                threads: 1);

    /// <summary>Verifies rectangles, points and key codes come back from the objects that hold them.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public Task Messages_ReadWhatTheObjectHolds() =>
        Gen.Select(Gen.Int[0, LargestSide], Gen.Int[0, LargestSide], Gen.Int[1, LargestSide], Gen.UShort, static (x, y, side, code) => new Read(x, y, side, code))
            .SampleAsync(
                static read => MainThread.RunAsync(() =>
                {
                    using var view = new NSView(new CGRect(read.X, read.Y, read.Side, read.Side));
                    using var press = NSEvent.KeyEvent(NSEventType.KeyDown, new(read.X, read.Y), NSEventModifierMask.None, 0, "a", read.Code);
                    var asked = view.Object;
                    var key = press.Object;
                    var frame = CocoaMessages.SendRect(asked, CocoaSelectors.Frame);
                    var point = CocoaMessages.SendPoint(key, CocoaSelectors.LocationInWindow);
                    return frame == new CoreGraphicsRect(read.X, read.Y, read.Side, read.Side)
                        && point == new CoreGraphicsPoint(read.X, read.Y)
                        && CocoaMessages.SendShort(key, CocoaSelectors.KeyCode) == read.Code;
                }),
                iter: FuzzCounts.CostlyIterations,
                threads: 1);

    /// <summary>Verifies each cursor shape names a system cursor and a drag with no event or no files does not start.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public Task CursorsAndDrags_AnyShape_AreSafe() =>
        Gen.Select(FuzzValues.Int, Name.Array[0, 3], static (shape, names) => new Shape(shape, names))
            .SampleAsync(
                static shape => MainThread.RunAsync(() =>
                {
                    CocoaFrameworks.Load();
                    var cursor = (PointerCursor)shape.Cursor;
                    using var view = new NSView(new CGRect(0, 0, 1, 1));
                    using var drag = new CocoaFileDrag(new ObjectiveCRuntimeHolds());
                    return !CocoaWindow.CursorSelectorOf(cursor).Equals(default(ObjectiveCSelector))
                        && !CocoaWindow.CursorOf(cursor).IsNone
                        && !drag.Start(view.Object, ObjectiveCObject.None, shape.Names);
                }),
                iter: FuzzCounts.CostlyIterations,
                threads: 1);

    /// <summary>Verifies a text client ignores calls made with an object that is not one of its clients.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public Task TextClient_IgnoresStrangers() =>
        Gen.Select(FuzzValues.Text, Gen.ULong, static (text, at) => new Stranger(text ?? string.Empty, at))
            .SampleAsync(
                static stranger => MainThread.RunAsync(() =>
                {
                    CocoaFrameworks.Load();
                    using var characters = new Signal<TypedCharacter>();
                    using var selections = new Signal<SurroundingSelection>();
                    using var composer = new CocoaTextComposer(characters, selections);
                    using var client = new CocoaTextClient(new ObjectiveCRuntimeHolds(), composer);
                    using var other = new NSObject();
                    using var words = new NSString(stranger.Text);
                    var target = other.Object;
                    client.Activate();
                    CocoaTextClient.InsertText(target, words.Object);
                    CocoaTextClient.SetMarkedText(target, words.Object, new(stranger.At, stranger.At));
                    CocoaTextClient.UnmarkText(target);
                    client.Moved();
                    return CocoaTextClient.ComposerOf(target) is null && !composer.HasMarkedText;
                }),
                iter: FuzzCounts.CostlyIterations,
                threads: 1);

    /// <summary>Verifies only a tag of an item the menu holds runs an action, and a target passes calls on until it is detached.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public Task Menus_AnyTag_RunsOnlyTheirItems() =>
        Gen.Select(Name.Array[1, 3], Gen.Int[0, MostItems], Gen.Int[-MostItems, MostItems + MostItems], static (titles, items, tag) => new Menus(titles, items, tag))
            .SampleAsync(static menus => MainThread.RunAsync(() => RunMenus(menus)), iter: FuzzCounts.CostlyIterations, threads: 1);

    /// <summary>Verifies the bridge reads its tree only for a screen reader, whatever order it is called in, and lets go when disposed.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public Task Bridge_AnyCalls_ReadOnlyForAReader() =>
        Gen.Int[0, 3].Array[1, 12]
            .SampleAsync(static calls => MainThread.RunAsync(() => RunBridge(calls)), iter: FuzzCounts.CostlyIterations, threads: 1);

    /// <summary>Shows generated menus, chooses a tag and checks what ran.</summary>
    /// <param name="menus">The menus and the tag.</param>
    /// <returns><see langword="true"/> when only an item's own tag ran it.</returns>
    private static bool RunMenus(Menus menus)
    {
        var application = NSApplication.SharedApplication;
        var before = application.MainMenu;
        var ran = 0;
        var quits = 0;
        var items = new NativeMenuItem[menus.Items];
        for (var i = 0; i < items.Length; i++)
        {
            items[i] = new("Item", "Ctrl+A", true, false, false, [], () => ran++);
        }

        using var bar = new CocoaMenuBar(() => quits++);
        CocoaMenuActions actions = new(bar.Fill, bar.Choose, bar.Quit, bar.Keep);
        using var target = new CocoaMenuTarget(new ObjectiveCRuntimeHolds(), actions);
        var app = application.Object;
        bar.Show(app, menus.Titles, _ => items, new("Hide", "Hide others", "Show all", "Quit"));
        bar.Restore(app);
        var menu = application.MainMenu!.ItemAt(1)!.Submenu!;
        CocoaMenuTarget.MenuNeedsUpdate(target.Object, menu.Object);
        var filled = (int)menu.Count == menus.Items;
        bar.Choose(menus.Tag);
        var chosen = ran == (menus.Tag >= 0 && menus.Tag < menus.Items ? 1 : 0);
        CocoaMenuTarget.QuitChosen(target.Object);
        using var item = new NSMenuItem(menus.Tag);
        CocoaMenuTarget.ItemChosen(target.Object, item.Object);
        var passed = CocoaMenuTarget.ActionsOf(target.Object) == actions;
        target.Detach();
        CocoaMenuTarget.QuitChosen(target.Object);
        bar.Keep(new InvalidOperationException("Kept."));
        var threw = Threw<InvalidOperationException>(bar.ThrowKeptFailure);
        bar.ThrowKeptFailure();
        application.MainMenu = before!;
        return filled && chosen && passed && threw && quits == 1 && !bar.MainMenu.IsNone;
    }

    /// <summary>Makes a run of calls on a bridge.</summary>
    /// <param name="calls">Which calls.</param>
    /// <returns><see langword="true"/> when the tree was read only as a reader needs.</returns>
    private static bool RunBridge(int[] calls)
    {
        using var tree = new CountingTree();
        using var view = new NSView(new CGRect(0, 0, 1, 1));
        var bridge = new MacAccessibilityBridge();
        var reading = false;
        var attached = false;
        var reads = 0;
        foreach (var call in calls)
        {
            switch (call)
            {
                case 0:
                {
                    bridge.Attach(tree);
                    attached = true;
                    reading = false;
                    break;
                }

                case 1:
                {
                    bridge.FollowVoiceOver(true);
                    reads += attached && !reading ? 1 : 0;
                    reading |= attached;
                    break;
                }

                case WithoutReader:
                {
                    bridge.FollowVoiceOver(false);
                    break;
                }

                default:
                {
                    _ = bridge.IsAssistiveTechnologyActive;
                    break;
                }
            }
        }

        var counted = tree.Reads >= reads && (reads > 0 || tree.Reads == 0);
        bridge.AttachView(view.Object);
        bridge.Dispose();
        return counted && !tree.Followed.HasObservers;
    }

    /// <summary>Tells whether a lookup is refused.</summary>
    /// <param name="lookup">The lookup.</param>
    /// <returns><see langword="true"/> when it threw.</returns>
    private static bool Refused(Action lookup) => Threw<InvalidOperationException>(lookup);

    /// <summary>Tells whether an action throws one kind of exception.</summary>
    /// <typeparam name="T">The kind.</typeparam>
    /// <param name="action">The action.</param>
    /// <returns><see langword="true"/> when it threw it.</returns>
    private static bool Threw<T>(Action action)
        where T : Exception
    {
        try
        {
            action();
            return false;
        }
        catch (T)
        {
            return true;
        }
    }

    /// <summary>A tree of one element that counts how often it is read.</summary>
    private sealed class CountingTree : IAccessibleTree, IDisposable
    {
        /// <summary>Gets the change stream.</summary>
        public Signal<AccessibleChange> Followed { get; } = new();

        /// <summary>Gets how many times an element was read.</summary>
        public int Reads { get; private set; }

        /// <inheritdoc/>
        public int RootId => 1;

        /// <inheritdoc/>
        public int FocusedId => 1;

        /// <inheritdoc/>
        public IObservable<AccessibleChange> Changes => Followed;

        /// <inheritdoc/>
        public AccessibleNode? Get(int id)
        {
            Reads++;
            return null;
        }

        /// <inheritdoc/>
        public int HitTest(int x, int y) => -1;

        /// <inheritdoc/>
        public bool DoAction(int id, int action) => false;

        /// <inheritdoc/>
        public bool Focus(int id) => false;

        /// <inheritdoc/>
        public bool SetCaret(int id, int offset) => false;

        /// <inheritdoc/>
        public void Dispose() => Followed.Dispose();
    }

    /// <summary>A string and how many times an array holds it.</summary>
    /// <param name="Text">The string.</param>
    /// <param name="Count">The times.</param>
    private sealed record Copies(string Text, int Count);

    /// <summary>What a file panel is asked for and answers.</summary>
    /// <param name="Patterns">The patterns of the filter.</param>
    /// <param name="Names">The names of the files chosen.</param>
    private sealed record Panel(string[] Patterns, string[] Names);

    /// <summary>What is pasted.</summary>
    /// <param name="Names">The files.</param>
    /// <param name="Bytes">The picture.</param>
    private sealed record Paste(string[] Names, byte[] Bytes);

    /// <summary>What is read from objects.</summary>
    /// <param name="X">The left edge.</param>
    /// <param name="Y">The bottom edge.</param>
    /// <param name="Side">The width and height.</param>
    /// <param name="Code">The key code.</param>
    private sealed record Read(int X, int Y, int Side, ushort Code);

    /// <summary>A cursor shape and files to drag.</summary>
    /// <param name="Cursor">The shape.</param>
    /// <param name="Names">The files.</param>
    private sealed record Shape(int Cursor, string[] Names);

    /// <summary>A call from an object that is no client.</summary>
    /// <param name="Text">The text.</param>
    /// <param name="At">The selection.</param>
    private sealed record Stranger(string Text, ulong At);

    /// <summary>Generated menus.</summary>
    /// <param name="Titles">The menu titles.</param>
    /// <param name="Items">The items of each menu.</param>
    /// <param name="Tag">The tag chosen.</param>
    private sealed record Menus(string[] Titles, int Items, int Tag);
}
