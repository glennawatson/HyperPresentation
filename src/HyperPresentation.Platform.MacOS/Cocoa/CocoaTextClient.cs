// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.Versioning;
using HyperPresentation.Rendering.Metal.ObjectiveC;

namespace HyperPresentation.Platform.MacOS.Cocoa;

/// <summary>
/// The Objective-C object that is a window's <c>NSTextInputClient</c>, and the <c>NSTextInputContext</c> that hands key events to the
/// input method through it.
/// </summary>
/// <remarks>
/// Source: <c>NSTextInputContext initWithClient:</c> and the <c>NSTextInputClient</c> protocol of AppKit. The class derives from
/// <c>NSObject</c> at run time and its owner field points at the <see cref="CocoaTextComposer"/>.
/// </remarks>
[DebuggerDisplay("CocoaTextClient: {_client.Object}")]
[SupportedOSPlatform("macos26.0")]
public sealed class CocoaTextClient : IDisposable
{
    /// <summary>The class, made the first time a client is.</summary>
    private readonly ObjectiveCOwnedClass _class;

    /// <summary>The client object, which this owns.</summary>
    private readonly ObjectiveCReference _client;

    /// <summary>The input context, which this owns.</summary>
    private readonly ObjectiveCReference _context;

    /// <summary>Initializes a new instance of the <see cref="CocoaTextClient"/> class.</summary>
    /// <param name="holds">Gives the objects back when disposed.</param>
    /// <param name="composer">Receives what the input method does.</param>
    /// <exception cref="InvalidOperationException">The runtime refused the class or made no object.</exception>
    public CocoaTextClient(IObjectiveCHolds holds, CocoaTextComposer composer)
    {
        ArgumentNullException.ThrowIfNull(composer);
        _class = ClassOf();
        var made = ObjectiveCMessages.Send(ObjectiveCMessages.Send(_class.Class.AsObject, CocoaSelectors.Alloc), CocoaSelectors.Init);
        _client = ObjectiveCReference.Adopt(holds, made.ToPointer()) ?? throw new InvalidOperationException("The text client class made no object.");
        _class.Owner.Attach(_client.Object, composer);
        composer.Holds = holds;
        var context = ObjectiveCMessages.Send(
            ObjectiveCMessages.Send(CocoaFrameworks.Class("NSTextInputContext"u8).AsObject, CocoaSelectors.Alloc),
            CocoaSelectors.InitWithClient,
            _client.Object);
        _context = ObjectiveCReference.Adopt(holds, context.ToPointer()) ?? throw new InvalidOperationException("AppKit made no input context.");
    }

    /// <summary>Gets the name of the client class.</summary>
    private static ReadOnlySpan<byte> ClassName => "HyperPresentationTextClient"u8;

    /// <summary>Finds the composer of a client object.</summary>
    /// <param name="client">The object AppKit called.</param>
    /// <returns>The composer, or <see langword="null"/> once the client is detached.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static CocoaTextComposer? ComposerOf(ObjectiveCObject client) => ClassOf().Owner.OwnerOf(client) as CocoaTextComposer;

    /// <summary>Commits the text AppKit passed.</summary>
    /// <param name="client">The object AppKit called.</param>
    /// <param name="text">A string or attributed string.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void InsertText(ObjectiveCObject client, ObjectiveCObject text) => InsertText(client, text, CocoaRange.None);

    /// <summary>Gives a client the text its input method settled on, in place of a range.</summary>
    /// <param name="client">The client.</param>
    /// <param name="text">The string.</param>
    /// <param name="replacement">The range it replaces.</param>
    public static void InsertText(ObjectiveCObject client, ObjectiveCObject text, CocoaRange replacement)
    {
        if (ComposerOf(client) is not { } composer)
        {
            return;
        }

        try
        {
            composer.Insert(Read(text), replacement);
        }
        catch (Exception failure)
        {
            composer.Fail(failure);
        }
    }

    /// <summary>Replaces the marked text with the text AppKit passed.</summary>
    /// <param name="client">The object AppKit called.</param>
    /// <param name="text">A string or attributed string.</param>
    /// <param name="selected">The selection in the text.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void SetMarkedText(ObjectiveCObject client, ObjectiveCObject text, CocoaRange selected) => SetMarkedText(client, text, selected, CocoaRange.None);

    /// <summary>Gives a client the text its input method is composing, over a range.</summary>
    /// <param name="client">The client.</param>
    /// <param name="text">The string.</param>
    /// <param name="selected">The part selected.</param>
    /// <param name="replacement">The range it is composed over.</param>
    public static void SetMarkedText(ObjectiveCObject client, ObjectiveCObject text, CocoaRange selected, CocoaRange replacement)
    {
        if (ComposerOf(client) is not { } composer)
        {
            return;
        }

        try
        {
            composer.Mark(Read(text), selected, replacement);
        }
        catch (Exception failure)
        {
            composer.Fail(failure);
        }
    }

    /// <summary>Ends the marked text.</summary>
    /// <param name="client">The object AppKit called.</param>
    public static void UnmarkText(ObjectiveCObject client)
    {
        if (ComposerOf(client) is not { } composer)
        {
            return;
        }

        try
        {
            composer.Unmark();
        }
        catch (Exception failure)
        {
            composer.Fail(failure);
        }
    }

    /// <summary>Makes the autoreleased string AppKit is given for a range of the control\x27s text.</summary>
    /// <param name="client">The client.</param>
    /// <param name="proposed">The range asked for.</param>
    /// <param name="actual">The range given.</param>
    /// <returns>An <c>NSAttributedString</c>, or nil.</returns>
    public static ObjectiveCObject AttributedSubstring(ObjectiveCObject client, CocoaRange proposed, out CocoaRange actual)
    {
        actual = CocoaRange.None;
        if (ComposerOf(client) is not { Holds: { } holds } composer || composer.Substring(proposed, out actual) is not { } text)
        {
            return default;
        }

        try
        {
            using var value = FoundationStrings.Create(holds, text);
            var made = ObjectiveCMessages.Send(
                ObjectiveCMessages.Send(CocoaFrameworks.Class("NSAttributedString"u8).AsObject, CocoaSelectors.Alloc),
                CocoaSelectors.InitWithString,
                ObjectiveCReference.ObjectOf(value));
            return ObjectiveCMessages.Send(made, CocoaSelectors.Autorelease);
        }
        catch (Exception failure)
        {
            composer.Fail(failure);
            return default;
        }
    }

    /// <summary>Hands a key event to the input method.</summary>
    /// <param name="keyEvent">The event.</param>
    /// <returns><see langword="true"/> when the input method or the client used it.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool Handle(ObjectiveCObject keyEvent) => ObjectiveCMessages.SendBoolean(_context.Object, CocoaSelectors.HandleEvent, keyEvent);

    /// <summary>Makes this context the one the input method works with.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Activate() => ObjectiveCMessages.SendVoid(_context.Object, CocoaSelectors.Activate);

    /// <summary>Tells the input method the text cursor moved.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Moved() => ObjectiveCMessages.SendVoid(_context.Object, CocoaSelectors.InvalidateCharacterCoordinates);

    /// <inheritdoc/>
    public void Dispose()
    {
        _class.Owner.Detach(_client.Object);
        _context.Dispose();
        _client.Dispose();
    }

    /// <summary>Reads the text of a string or an attributed string.</summary>
    /// <param name="text">The object.</param>
    /// <returns>The text.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static string Read(ObjectiveCObject text)
    {
        ObjectiveCObject stringSelector = new(CocoaSelectors.String.ToPointer());
        var attributed = ObjectiveCMessages.SendBoolean(text, CocoaSelectors.RespondsToSelector, stringSelector);
        return FoundationStrings.Read(attributed ? ObjectiveCMessages.Send(text, CocoaSelectors.String) : text);
    }

    /// <summary>Finds the client class, or makes it the first time.</summary>
    /// <returns>The class.</returns>
    private static ObjectiveCOwnedClass ClassOf()
    {
        var made = ObjectiveCOwnedClasses.Define(CocoaFrameworks.Class("NSObject"u8), ClassName, CocoaTextCallbacks.Methods());
        _ = NativeMethods.AddProtocol(made.Class.ToPointer(), NativeMethods.GetProtocol("NSTextInputClient\0"u8));
        return made;
    }
}
