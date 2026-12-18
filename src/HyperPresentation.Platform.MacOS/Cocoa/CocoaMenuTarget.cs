// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.Versioning;
using HyperPresentation.Rendering.Metal.ObjectiveC;

namespace HyperPresentation.Platform.MacOS.Cocoa;

/// <summary>
/// The Objective-C object that receives the menus' delegate calls and the items' actions and hands them to the menu bar. It is an
/// instance of <c>HyperPresentationMenuTarget</c>, a class derived from <c>NSObject</c> at run time whose <c>menuNeedsUpdate:</c>,
/// <c>itemChosen:</c> and <c>quitChosen:</c> methods are <c>UnmanagedCallersOnly</c> functions, and whose owner field points at the
/// <see cref="CocoaMenuActions"/> until the target is detached.
/// </summary>
[DebuggerDisplay("CocoaMenuTarget: {Object}")]
[SupportedOSPlatform("macos26.0")]
public sealed class CocoaMenuTarget : IDisposable
{
    /// <summary>The class, made the first time a target is.</summary>
    private readonly ObjectiveCOwnedClass _class;

    /// <summary>The target object, which this owns.</summary>
    private readonly ObjectiveCReference _target;

    /// <summary>Initializes a new instance of the <see cref="CocoaMenuTarget"/> class.</summary>
    /// <param name="holds">Gives the object back when disposed.</param>
    /// <param name="actions">What the menu bar does for each call, until the target is detached.</param>
    /// <exception cref="InvalidOperationException">The runtime refused the class or made no object.</exception>
    public CocoaMenuTarget(IObjectiveCHolds holds, CocoaMenuActions actions)
    {
        ArgumentNullException.ThrowIfNull(actions);
        _class = ClassOf();
        var made = ObjectiveCMessages.Send(ObjectiveCMessages.Send(_class.Class.AsObject, CocoaSelectors.Alloc), CocoaSelectors.Init);
        _target = ObjectiveCReference.Adopt(holds, made.ToPointer()) ?? throw new InvalidOperationException("The menu target class made no object.");
        _class.Owner.Attach(_target.Object, actions);
    }

    /// <summary>Gets the target object, to set as a menu's delegate and an item's target.</summary>
    public ObjectiveCObject Object => _target.Object;

    /// <summary>Gets the name of the target class.</summary>
    private static ReadOnlySpan<byte> ClassName => "HyperPresentationMenuTarget"u8;

    /// <summary>Finds the actions of a target object.</summary>
    /// <param name="target">The object AppKit called.</param>
    /// <returns>The actions, or <see langword="null"/> once the target is detached.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static CocoaMenuActions? ActionsOf(ObjectiveCObject target) => ClassOf().Owner.OwnerOf(target) as CocoaMenuActions;

    /// <summary>Fills a menu just before it opens.</summary>
    /// <param name="target">The object AppKit called.</param>
    /// <param name="menu">The menu.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void MenuNeedsUpdate(ObjectiveCObject target, ObjectiveCObject menu) =>
        Run(target, menu, static (actions, opening) => actions.Fill(opening));

    /// <summary>Runs the item chosen.</summary>
    /// <param name="target">The object AppKit called.</param>
    /// <param name="item">The menu item, whose tag says which action it runs.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void ItemChosen(ObjectiveCObject target, ObjectiveCObject item) =>
        Run(target, item, static (actions, chosen) => actions.Choose(ObjectiveCMessages.SendInteger(chosen, CocoaSelectors.Tag)));

    /// <summary>Asks the window to close, as Quit does.</summary>
    /// <param name="target">The object AppKit called.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void QuitChosen(ObjectiveCObject target) => Run(target, ObjectiveCObject.None, static (actions, _) => actions.Quit());

    /// <summary>Lets go of the menu bar, after which AppKit's late calls do nothing.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Detach() => _class.Owner.Detach(_target.Object);

    /// <inheritdoc/>
    public void Dispose()
    {
        Detach();
        _target.Dispose();
    }

    /// <summary>
    /// Makes one of AppKit's calls on the menu bar. An exception cannot leave the call, as AppKit's native frames are below it, so it
    /// is handed to the menu bar, which throws it from the event pump once AppKit has returned.
    /// </summary>
    /// <param name="target">The object AppKit called.</param>
    /// <param name="argument">The menu or item AppKit passed.</param>
    /// <param name="call">What to do with the menu bar's actions.</param>
    private static void Run(ObjectiveCObject target, ObjectiveCObject argument, Action<CocoaMenuActions, ObjectiveCObject> call)
    {
        if (ActionsOf(target) is not { } actions)
        {
            return;
        }

        try
        {
            call(actions, argument);
        }
        catch (Exception failure)
        {
            actions.Fail(failure);
        }
    }

    /// <summary>Finds the target class, or makes it the first time.</summary>
    /// <returns>The class.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static ObjectiveCOwnedClass ClassOf() =>
        ObjectiveCOwnedClasses.Define(CocoaFrameworks.Class("NSObject"u8), ClassName, CocoaMenuCallbacks.Methods());
}
