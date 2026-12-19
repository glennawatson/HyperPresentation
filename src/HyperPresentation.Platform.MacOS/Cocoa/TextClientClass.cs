// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using HyperPresentation.Rendering.Metal.ObjectiveC;

namespace HyperPresentation.Platform.MacOS.Cocoa;

/// <summary>Registers the class that takes typed text.</summary>
internal static class TextClientClass
{
    /// <summary>Reads the text of a string or an attributed string.</summary>
    /// <param name="text">The object.</param>
    /// <returns>The text.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static string Read(ObjectiveCObject text)
    {
        ObjectiveCObject stringSelector = new(CocoaSelectors.String.ToPointer());
        var attributed = ObjectiveCMessages.SendBoolean(text, CocoaSelectors.RespondsToSelector, stringSelector);
        return FoundationStrings.Read(attributed ? ObjectiveCMessages.Send(text, CocoaSelectors.String) : text);
    }

    /// <summary>Finds the client class, or makes it the first time.</summary>
    /// <returns>The class.</returns>
    internal static ObjectiveCOwnedClass ClassOf()
    {
        var made = ObjectiveCOwnedClasses.Define(CocoaFrameworks.Class("NSObject"u8), CocoaTextClient.ClassName, CocoaTextCallbacks.Methods());
        _ = NativeMethods.AddProtocol(made.Class.ToPointer(), NativeMethods.GetProtocol("NSTextInputClient\0"u8));
        return made;
    }
}
