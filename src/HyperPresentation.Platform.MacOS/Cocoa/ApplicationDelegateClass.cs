// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using HyperPresentation.Rendering.Metal.ObjectiveC;

namespace HyperPresentation.Platform.MacOS.Cocoa;

/// <summary>Registers the class of the application delegate.</summary>
internal static class ApplicationDelegateClass
{
    /// <summary>Finds the class of the delegate, or makes it the first time.</summary>
    /// <returns>The class.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static ObjectiveCOwnedClass ClassOf() =>
        ObjectiveCOwnedClasses.Define(CocoaFrameworks.Class("NSObject"u8), CocoaApplicationDelegate.ClassName, CocoaApplicationCallbacks.Methods());

    /// <summary>Reads what an <c>NSURL</c> asks to open: a file's path, or a link's text.</summary>
    /// <param name="url">The URL.</param>
    /// <returns>The path or the text.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static string ItemOf(ObjectiveCObject url) =>
        FoundationStrings.Read(ObjectiveCMessages.Send(url, ObjectiveCMessages.SendBoolean(url, CocoaSelectors.IsFileUrl) ? CocoaSelectors.Path : CocoaSelectors.AbsoluteString));
}
