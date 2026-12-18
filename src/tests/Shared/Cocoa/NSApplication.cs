// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Rendering.Metal.ObjectiveC;

namespace HyperPresentation.Testing.Cocoa;

/// <summary>The shared <c>NSApplication</c>.</summary>
internal sealed class NSApplication
{
    /// <summary>The application.</summary>
    private readonly ObjectiveCObject _value;

    /// <summary>Initializes a new instance of the <see cref="NSApplication"/> class.</summary>
    /// <param name="value">The application.</param>
    private NSApplication(ObjectiveCObject value) => _value = value;

    /// <summary>Gets the shared application, which the first call makes.</summary>
    internal static NSApplication SharedApplication =>
        new(ObjectiveCMessages.Send(NativeObjects.Class("NSApplication"u8), NativeObjects.Selector("sharedApplication"u8)));

    /// <summary>Gets the application as the runtime sees it.</summary>
    internal ObjectiveCObject Object => _value;

    /// <summary>Gets or sets the menu bar.</summary>
    internal NSMenu? MainMenu
    {
        get
        {
            var menu = ObjectiveCMessages.Send(_value, NativeObjects.Selector("mainMenu"u8));
            return menu.IsNone ? null : new(menu);
        }

        set => ObjectiveCMessages.SendVoid(_value, NativeObjects.Selector("setMainMenu:"u8), value?.Object ?? ObjectiveCObject.None);
    }

    /// <summary>Gets the window of the modal session, or none.</summary>
    internal NSWindow? ModalWindow
    {
        get
        {
            var window = ObjectiveCMessages.Send(_value, NativeObjects.Selector("modalWindow"u8));
            return window.IsNone ? null : new(window);
        }
    }

    /// <summary>Adds an event to the end of the queue.</summary>
    /// <param name="posted">The event.</param>
    internal void PostEvent(NSEvent posted) =>
        NativeMethods.SendPost(_value.ToPointer(), NativeObjects.Selector("postEvent:atStart:"u8).ToPointer(), posted.Object.ToPointer(), 0);

    /// <summary>Finds a window by its number.</summary>
    /// <param name="number">The number.</param>
    /// <returns>The window, or none.</returns>
    internal NSWindow? WindowWithWindowNumber(nint number)
    {
        var window = ObjectiveCMessages.Send(_value, NativeObjects.Selector("windowWithWindowNumber:"u8), (nuint)number);
        return window.IsNone ? null : new(window);
    }

    /// <summary>Sends an action to a target.</summary>
    /// <param name="action">The action's selector.</param>
    /// <param name="target">The target.</param>
    /// <returns><see langword="true"/> when it was taken.</returns>
    internal bool SendAction(ObjectiveCSelector action, INativeObject target) =>
        NativeMethods.SendAction(_value.ToPointer(), NativeObjects.Selector("sendAction:to:from:"u8).ToPointer(), action.ToPointer(), target.Object.ToPointer(), 0) != 0;

    /// <summary>Ends the modal session without an answer.</summary>
    internal void AbortModal() => ObjectiveCMessages.SendVoid(_value, NativeObjects.Selector("abortModal"u8));

    /// <summary>Runs the application's loop on this thread, which must be the main one.</summary>
    internal void Run() => ObjectiveCMessages.SendVoid(_value, NativeObjects.Selector("run"u8));
}
