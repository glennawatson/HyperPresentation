// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using HyperPresentation.Rendering.Metal.ObjectiveC;

namespace HyperPresentation.Platform.MacOS.Cocoa;

/// <summary>The functions AppKit calls as the <c>NSTextInputClient</c> methods of the text client class.</summary>
/// <remarks>
/// Part of the native layer: it is internal because AppKit reaches the methods only through raw function pointers. It stays unsafe for the
/// same reason as <see cref="CocoaMenuCallbacks"/>: <c>UnmanagedCallersOnly</c> methods are reached only through <c>&amp;Method</c>, and
/// a <c>[LibraryImport]</c> only calls out. <see cref="CocoaTextClient"/> is the public type above it.
/// </remarks>
[SupportedOSPlatform("macos26.0")]
internal static unsafe class CocoaTextCallbacks
{
    /// <summary>Gets the methods to add to the text client class.</summary>
    /// <returns>The methods.</returns>
    internal static ObjectiveCMethod[] Methods() =>
    [
        new(CocoaSelectors.InsertText, (nint)(delegate* unmanaged<nint, nint, nint, CocoaRange, void>)&InsertText, "v@:@{_NSRange=QQ}"),
        new(CocoaSelectors.DoCommand, (nint)(delegate* unmanaged<nint, nint, nint, void>)&DoCommand, "v@::"),
        new(CocoaSelectors.SetMarkedText, (nint)(delegate* unmanaged<nint, nint, nint, CocoaRange, CocoaRange, void>)&SetMarkedText, "v@:@{_NSRange=QQ}{_NSRange=QQ}"),
        new(CocoaSelectors.UnmarkText, (nint)(delegate* unmanaged<nint, nint, void>)&UnmarkText, "v@:"),
        new(CocoaSelectors.SelectedRange, (nint)(delegate* unmanaged<nint, nint, CocoaRange>)&SelectedRange, "{_NSRange=QQ}@:"),
        new(CocoaSelectors.MarkedRange, (nint)(delegate* unmanaged<nint, nint, CocoaRange>)&MarkedRange, "{_NSRange=QQ}@:"),
        new(CocoaSelectors.HasMarkedText, (nint)(delegate* unmanaged<nint, nint, byte>)&HasMarkedText, "c@:"),
        new(CocoaSelectors.AttributedSubstring, (nint)(delegate* unmanaged<nint, nint, CocoaRange, CocoaRange*, nint>)&AttributedSubstring, "@@:{_NSRange=QQ}^{_NSRange=QQ}"),
        new(CocoaSelectors.ValidAttributes, (nint)(delegate* unmanaged<nint, nint, nint>)&ValidAttributes, "@@:"),
        new(CocoaSelectors.FirstRect, (nint)(delegate* unmanaged<nint, nint, CocoaRange, CocoaRange*, CoreGraphicsRect>)&FirstRect, "{CGRect={CGPoint=dd}{CGSize=dd}}@:{_NSRange=QQ}^{_NSRange=QQ}"),
        new(CocoaSelectors.CharacterIndex, (nint)(delegate* unmanaged<nint, nint, CoreGraphicsPoint, ulong>)&CharacterIndex, "Q@:{CGPoint=dd}"),
    ];

    /// <summary>The body of <c>insertText:replacementRange:</c>.</summary>
    /// <param name="client">The client object.</param>
    /// <param name="selector">The selector.</param>
    /// <param name="text">A string or attributed string.</param>
    /// <param name="replacement">The range to replace.</param>
    [UnmanagedCallersOnly]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void InsertText(nint client, nint selector, nint text, CocoaRange replacement) => CocoaTextClient.InsertText(new(client), new(text), replacement);

    /// <summary>The body of <c>doCommandBySelector:</c>, which does nothing.</summary>
    /// <param name="client">The client object.</param>
    /// <param name="selector">The selector.</param>
    /// <param name="command">The command.</param>
    /// <remarks>Editing keys are already reported as key events.</remarks>
    [UnmanagedCallersOnly]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void DoCommand(nint client, nint selector, nint command)
    {
    }

    /// <summary>The body of <c>setMarkedText:selectedRange:replacementRange:</c>.</summary>
    /// <param name="client">The client object.</param>
    /// <param name="selector">The selector.</param>
    /// <param name="text">A string or attributed string.</param>
    /// <param name="selected">The selection in the text.</param>
    /// <param name="replacement">The range to replace.</param>
    [UnmanagedCallersOnly]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void SetMarkedText(nint client, nint selector, nint text, CocoaRange selected, CocoaRange replacement) =>
        CocoaTextClient.SetMarkedText(new(client), new(text), selected, replacement);

    /// <summary>The body of <c>unmarkText</c>.</summary>
    /// <param name="client">The client object.</param>
    /// <param name="selector">The selector.</param>
    [UnmanagedCallersOnly]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void UnmarkText(nint client, nint selector) => CocoaTextClient.UnmarkText(new(client));

    /// <summary>The body of <c>selectedRange</c>.</summary>
    /// <param name="client">The client object.</param>
    /// <param name="selector">The selector.</param>
    /// <returns>An empty range at the start.</returns>
    /// <remarks>The window keeps no text, so the selection is the start of the marked text.</remarks>
    [UnmanagedCallersOnly]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static CocoaRange SelectedRange(nint client, nint selector) => CocoaTextClient.ComposerOf(new(client))?.SelectedRange ?? default;

    /// <summary>The body of <c>markedRange</c>.</summary>
    /// <param name="client">The client object.</param>
    /// <param name="selector">The selector.</param>
    /// <returns>The range.</returns>
    [UnmanagedCallersOnly]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static CocoaRange MarkedRange(nint client, nint selector) =>
        CocoaTextClient.ComposerOf(new(client))?.MarkedRange ?? CocoaRange.None;

    /// <summary>The body of <c>hasMarkedText</c>.</summary>
    /// <param name="client">The client object.</param>
    /// <param name="selector">The selector.</param>
    /// <returns>1 when text is marked.</returns>
    [UnmanagedCallersOnly]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static byte HasMarkedText(nint client, nint selector) =>
        CocoaTextClient.ComposerOf(new(client)) is { HasMarkedText: true } ? (byte)1 : (byte)0;

    /// <summary>The body of <c>attributedSubstringForProposedRange:actualRange:</c>.</summary>
    /// <param name="client">The client object.</param>
    /// <param name="selector">The selector.</param>
    /// <param name="proposed">The range asked for.</param>
    /// <param name="actual">Receives the range given.</param>
    /// <returns>No string.</returns>
    [UnmanagedCallersOnly]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static nint AttributedSubstring(nint client, nint selector, CocoaRange proposed, CocoaRange* actual)
    {
        var text = CocoaTextClient.AttributedSubstring(new(client), proposed, out var given);
        if (actual is not null)
        {
            *actual = given;
        }

        return text.ToPointer();
    }

    /// <summary>The body of <c>validAttributesForMarkedText</c>.</summary>
    /// <param name="client">The client object.</param>
    /// <param name="selector">The selector.</param>
    /// <returns>An empty array.</returns>
    [UnmanagedCallersOnly]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static nint ValidAttributes(nint client, nint selector) => CocoaArrays.Of([]).ToPointer();

    /// <summary>The body of <c>firstRectForCharacterRange:actualRange:</c>.</summary>
    /// <param name="client">The client object.</param>
    /// <param name="selector">The selector.</param>
    /// <param name="range">The range asked about.</param>
    /// <param name="actual">Receives the range answered, when not null.</param>
    /// <returns>The text cursor's rectangle in screen points.</returns>
    [UnmanagedCallersOnly]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static CoreGraphicsRect FirstRect(nint client, nint selector, CocoaRange range, CocoaRange* actual)
    {
        if (actual is not null)
        {
            *actual = range;
        }

        return CocoaTextClient.ComposerOf(new(client))?.ScreenArea ?? default;
    }

    /// <summary>The body of <c>characterIndexForPoint:</c>.</summary>
    /// <param name="client">The client object.</param>
    /// <param name="selector">The selector.</param>
    /// <param name="point">The point.</param>
    /// <returns><c>NSNotFound</c>.</returns>
    [UnmanagedCallersOnly]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static ulong CharacterIndex(nint client, nint selector, CoreGraphicsPoint point) => CocoaRange.NotFound;
}
