// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using HyperPresentation.Rendering.Metal.ObjectiveC;

namespace HyperPresentation.Platform.MacOS.Cocoa;

/// <summary>Adds items to a Cocoa menu.</summary>
internal static class CocoaMenuItems
{
    /// <summary>Adds a separator line, an autoreleased item the menu takes its own hold on.</summary>
    /// <param name="menu">The menu.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static void AddSeparator(ObjectiveCObject menu) =>
        ObjectiveCMessages.SendVoid(menu, CocoaSelectors.AddItem, ObjectiveCMessages.Send(CocoaFrameworks.Class(CocoaMenuBar.MenuItemClass).AsObject, CocoaSelectors.SeparatorItem));
}
