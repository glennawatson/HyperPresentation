// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Rendering.Metal.ObjectiveC;

namespace HyperPresentation.Testing.Cocoa;

/// <summary>The general pasteboard, as another program sees it.</summary>
internal static class NSPasteboard
{
    /// <summary>Reads the text of a type.</summary>
    /// <param name="type">The uniform type.</param>
    /// <returns>The text, or <see langword="null"/> when the pasteboard holds none.</returns>
    internal static string? GetStringForType(string type)
    {
        using NSString text = new(type);
        var value = ObjectiveCMessages.Send(General(), NativeObjects.Selector("stringForType:"u8), text.Object);
        return value.IsNone ? null : FoundationStrings.Read(value);
    }

    /// <summary>Empties the pasteboard.</summary>
    internal static void ClearContents() => _ = ObjectiveCMessages.SendInteger(General(), NativeObjects.Selector("clearContents"u8));

    /// <summary>Gets the general pasteboard.</summary>
    /// <returns>The pasteboard.</returns>
    private static ObjectiveCObject General() =>
        ObjectiveCMessages.Send(NativeObjects.Class("NSPasteboard"u8), NativeObjects.Selector("generalPasteboard"u8));
}
