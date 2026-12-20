// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Platform.MacOS.Cocoa;
using HyperPresentation.Rendering.Metal.ObjectiveC;

namespace HyperPresentation.Testing.Cocoa;

/// <summary>What the test objects share: the runtime's holds, classes, selectors and text.</summary>
internal static class NativeObjects
{
    /// <summary>Gets the holds on the test objects, which are given back on the main thread.</summary>
    internal static IObjectiveCHolds Holds { get; } = new MainThreadHolds();

    /// <summary>Gets a class of a system framework.</summary>
    /// <param name="name">The class name.</param>
    /// <returns>The class as an object.</returns>
    internal static ObjectiveCObject Class(ReadOnlySpan<byte> name)
    {
        // A plain .NET process has no AppKit until something loads it, and a test can be the first to ask for a class of it.
        CocoaFrameworks.Load();
        return CocoaFrameworks.Class(name).AsObject;
    }

    /// <summary>Gets a selector.</summary>
    /// <param name="name">The selector's name.</param>
    /// <returns>The selector.</returns>
    internal static ObjectiveCSelector Selector(ReadOnlySpan<byte> name) => ObjectiveCSelector.Register(name);

    /// <summary>Makes an object the caller owns, as <c>alloc</c> and <c>init</c> do.</summary>
    /// <param name="name">The class name.</param>
    /// <returns>The hold on the object.</returns>
    internal static ObjectiveCReference? New(ReadOnlySpan<byte> name) =>
        ObjectiveCReference.Adopt(Holds, ObjectiveCMessages.Send(Allocate(name), Selector("init"u8)).ToPointer());

    /// <summary>Allocates an object for an initializer.</summary>
    /// <param name="name">The class name.</param>
    /// <returns>The object, not yet initialized.</returns>
    internal static ObjectiveCObject Allocate(ReadOnlySpan<byte> name) => ObjectiveCMessages.Send(Class(name), Selector("alloc"u8));

    /// <summary>Reads an <c>NSString</c> a message answers with.</summary>
    /// <param name="receiver">The object asked.</param>
    /// <param name="selector">The message.</param>
    /// <returns>The text, or <see langword="null"/> for <c>nil</c>.</returns>
    internal static string? Text(ObjectiveCObject receiver, ReadOnlySpan<byte> selector)
    {
        var text = ObjectiveCMessages.Send(receiver, Selector(selector));
        return text.IsNone ? null : FoundationStrings.Read(text);
    }
}
