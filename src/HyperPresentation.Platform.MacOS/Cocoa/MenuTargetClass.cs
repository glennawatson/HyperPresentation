// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using HyperPresentation.Rendering.Metal.ObjectiveC;

namespace HyperPresentation.Platform.MacOS.Cocoa;

/// <summary>Registers the class that runs menu items.</summary>
internal static class MenuTargetClass
{
    /// <summary>
    /// Makes one of AppKit's calls on the menu bar. An exception cannot leave the call, as AppKit's native frames are below it, so it
    /// is handed to the menu bar, which throws it from the event pump once AppKit has returned.
    /// </summary>
    /// <param name="target">The object AppKit called.</param>
    /// <param name="argument">The menu or item AppKit passed.</param>
    /// <param name="call">What to do with the menu bar's actions.</param>
    internal static void Run(ObjectiveCObject target, ObjectiveCObject argument, Action<CocoaMenuActions, ObjectiveCObject> call)
    {
        if (CocoaMenuTarget.ActionsOf(target) is not { } actions)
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
    internal static ObjectiveCOwnedClass ClassOf() =>
        ObjectiveCOwnedClasses.Define(CocoaFrameworks.Class("NSObject"u8), CocoaMenuTarget.ClassName, CocoaMenuCallbacks.Methods());
}
