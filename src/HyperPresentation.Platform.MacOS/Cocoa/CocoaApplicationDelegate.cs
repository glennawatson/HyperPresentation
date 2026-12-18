// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.Versioning;
using HyperPresentation.Rendering.Metal.ObjectiveC;
using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Platform.MacOS.Cocoa;

/// <summary>
/// The one delegate of the process's <c>NSApplication</c>, which every window and system monitor of the app reports to. It is an instance of
/// <c>HyperPresentationApplicationDelegate</c>, a class derived from <c>NSObject</c> at run time, and lives as long as the process. It
/// receives the files and links the system asks the app to open, and the request to quit from the Dock, the Quit menu item and log out.
/// </summary>
/// <remarks>
/// Sources: NSApplicationDelegate application:openURLs: and applicationShouldTerminate:, and NSApplication
/// replyToApplicationShouldTerminate:. It is installed before <c>finishLaunching</c>, which is when AppKit hands over the files the app was
/// started to open. An app that set its own delegate keeps it: nothing here is installed then.
/// </remarks>
[DebuggerDisplay("CocoaApplicationDelegate: {_windows.Count} windows")]
[SupportedOSPlatform("macos26.0")]
internal sealed class CocoaApplicationDelegate
{
    /// <summary>Decides and sends the answer to a request to quit.</summary>
    private readonly CocoaTermination _termination;

    /// <summary>The windows that are open.</summary>
    private readonly List<ICocoaClosable> _windows = [];

    /// <summary>The monitors that tell the app of the system.</summary>
    private readonly List<CocoaSystemMonitor> _monitors = [];

    /// <summary>The delegate object, which this owns for the rest of the process.</summary>
    private readonly ObjectiveCReference _object;

    /// <summary>Initializes a new instance of the <see cref="CocoaApplicationDelegate"/> class.</summary>
    /// <param name="application">The application object.</param>
    /// <exception cref="InvalidOperationException">The runtime made no object.</exception>
    private CocoaApplicationDelegate(ObjectiveCObject application)
    {
        _termination = new(reply => ObjectiveCMessages.SendVoid(application, CocoaSelectors.ReplyToApplicationShouldTerminate, reply));
        var made = ObjectiveCMessages.Send(ObjectiveCMessages.Send(ClassOf().Class.AsObject, CocoaSelectors.Alloc), CocoaSelectors.Init);
        _object = ObjectiveCReference.Adopt(new ObjectiveCRuntimeHolds(), made.ToPointer()) ?? throw new InvalidOperationException("The application delegate class made no object.");
    }

    /// <summary>Gets the files and links the system asked the app to open, each batch as the paths of files and the text of links.</summary>
    internal CocoaOpenedItems Opened { get; } = new();

    /// <summary>Gets the number of open windows.</summary>
    internal int WindowCount => _windows.Count;

    /// <summary>Gets the name of the delegate class.</summary>
    private static ReadOnlySpan<byte> ClassName => "HyperPresentationApplicationDelegate"u8;

    /// <summary>Finds the delegate of the process's application, or installs it, for a caller that has no window yet. Use it on the main thread.</summary>
    /// <returns>The delegate, or <see langword="null"/> when the app set a delegate of its own.</returns>
    internal static CocoaApplicationDelegate? Shared()
    {
        CocoaFrameworks.Load();
        using var pool = AutoreleasePoolScope.Push();
        return Install(ObjectiveCMessages.Send(CocoaFrameworks.Class("NSApplication"u8).AsObject, CocoaSelectors.SharedApplication));
    }

    /// <summary>Finds the delegate the application has, or makes it the application's delegate when the application has none.</summary>
    /// <param name="application">The application object.</param>
    /// <returns>The delegate, or <see langword="null"/> when the app set a delegate of its own.</returns>
    internal static CocoaApplicationDelegate? Install(ObjectiveCObject application)
    {
        var current = ObjectiveCMessages.Send(application, CocoaSelectors.Delegate);
        if (!current.IsNone)
        {
            return OwnerOf(current);
        }

        var made = new CocoaApplicationDelegate(application);
        ClassOf().Owner.Attach(made._object.Object, made);
        ObjectiveCMessages.SendVoid(application, CocoaSelectors.SetDelegate, made._object.Object);
        return made;
    }

    /// <summary>Finds the delegate an object is.</summary>
    /// <param name="instance">The object AppKit called.</param>
    /// <returns>The delegate, or <see langword="null"/> for any other object.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static CocoaApplicationDelegate? OwnerOf(ObjectiveCObject instance) =>
        ClassOf().OwnerOf(instance, CocoaSelectors.IsKindOfClass) as CocoaApplicationDelegate;

    /// <summary>Adds a window, which a request to quit asks to close.</summary>
    /// <param name="window">The window.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal void AddWindow(ICocoaClosable window) => _windows.Add(window);

    /// <summary>Removes a window that closed, which may be the one a request to quit waits for.</summary>
    /// <param name="window">The window.</param>
    internal void RemoveWindow(ICocoaClosable window)
    {
        _ = _windows.Remove(window);
        _termination.WindowClosed(_windows.Count);
    }

    /// <summary>Adds a monitor, which a request to quit tells first.</summary>
    /// <param name="monitor">The monitor.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal void AddMonitor(CocoaSystemMonitor monitor) => _monitors.Add(monitor);

    /// <summary>Removes a monitor that was disposed.</summary>
    /// <param name="monitor">The monitor.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal void RemoveMonitor(CocoaSystemMonitor monitor) => _ = _monitors.Remove(monitor);

    /// <summary>
    /// Answers <c>applicationShouldTerminate:</c>. The app is told the session is ending and may refuse; then every window is asked to
    /// close the way a person closes it, so the app asks about unsaved work. The application ends once the last window is closed.
    /// </summary>
    /// <returns>The reply for AppKit: cancel, now or later.</returns>
    internal nuint ShouldTerminate()
    {
        var refused = _monitors.Count > 0 && _monitors[0].Raise(SystemNoticeKind.SessionEnding).Cancel;
        if (!refused)
        {
            foreach (var window in _windows.ToArray())
            {
                window.AskToClose();
            }
        }

        return _termination.Begin(refused, _windows.Count);
    }

    /// <summary>Answers a request to quit that is waiting with a refusal, because the app decided to stay open.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal void StayRunning() => _termination.Refuse();

    /// <summary>Passes on the files and links the system asked the app to open.</summary>
    /// <param name="urls">The <c>NSArray</c> of <c>NSURL</c>.</param>
    internal void OpenUrls(ObjectiveCObject urls)
    {
        var items = new string[urls.IsNone ? 0 : (int)ObjectiveCMessages.SendUnsigned(urls, CocoaSelectors.Count)];
        for (var i = 0; i < items.Length; i++)
        {
            items[i] = ItemOf(ObjectiveCMessages.Send(urls, CocoaSelectors.ObjectAtIndex, (nuint)i));
        }

        Opened.Add(items);
    }

    /// <summary>Finds the class of the delegate, or makes it the first time.</summary>
    /// <returns>The class.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static ObjectiveCOwnedClass ClassOf() =>
        ObjectiveCOwnedClasses.Define(CocoaFrameworks.Class("NSObject"u8), ClassName, CocoaApplicationCallbacks.Methods());

    /// <summary>Reads what an <c>NSURL</c> asks to open: a file's path, or a link's text.</summary>
    /// <param name="url">The URL.</param>
    /// <returns>The path or the text.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static string ItemOf(ObjectiveCObject url) =>
        FoundationStrings.Read(ObjectiveCMessages.Send(url, ObjectiveCMessages.SendBoolean(url, CocoaSelectors.IsFileUrl) ? CocoaSelectors.Path : CocoaSelectors.AbsoluteString));
}
