// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using HyperPresentation.Rendering.Metal.ObjectiveC;

namespace HyperPresentation.Platform.MacOS.Cocoa;

/// <summary>The functions VoiceOver reaches as the methods of the accessibility element class: actions and the navigable text methods.</summary>
/// <remarks>
/// Part of the native layer: it is internal because AppKit reaches the methods only through raw function pointers. An exception that
/// escaped one would end the process, so each answers "not done" or "nothing there" for a failure.
/// </remarks>
[SupportedOSPlatform("macos26.0")]
internal static unsafe class MacElementCallbacks
{
    /// <summary>The type encoding of a method that takes nothing and returns a boolean.</summary>
    private const string ReturnsBoolean = "c@:";

    /// <summary>The type encoding of <c>accessibilityStringForRange:</c>.</summary>
    private const string StringForRangeTypes = "@@:{_NSRange=QQ}";

    /// <summary>The type encoding of <c>accessibilityRangeForLine:</c>.</summary>
    private const string RangeForLineTypes = "{_NSRange=QQ}@:q";

    /// <summary>The type encoding of <c>accessibilityLineForIndex:</c>.</summary>
    private const string LineForIndexTypes = "q@:q";

    /// <summary>The type encoding of <c>accessibilityFrameForRange:</c>.</summary>
    private const string FrameForRangeTypes = "{CGRect={CGPoint=dd}{CGSize=dd}}@:{_NSRange=QQ}";

    /// <summary>The type encoding of a method that takes nothing and returns a range.</summary>
    private const string ReturnsRange = "{_NSRange=QQ}@:";

    /// <summary>The type encoding of a method that takes nothing and returns an integer.</summary>
    private const string ReturnsInteger = "q@:";

    /// <summary>What VoiceOver asks an element to do.</summary>
    private enum ElementAction
    {
        /// <summary>Press, the element's default action.</summary>
        Press = 0,

        /// <summary>Move the value up one step.</summary>
        Increase = 1,

        /// <summary>Move the value down one step.</summary>
        Decrease = 2,
    }

    /// <summary>Gets the methods to add to the element class.</summary>
    /// <returns>The methods.</returns>
    internal static ObjectiveCMethod[] Methods() =>
    [
        new(CocoaSelectors.AccessibilityPerformPress, (nint)(delegate* unmanaged<nint, nint, byte>)&PerformPress, ReturnsBoolean),
        new(CocoaSelectors.AccessibilityPerformIncrement, (nint)(delegate* unmanaged<nint, nint, byte>)&PerformIncrement, ReturnsBoolean),
        new(CocoaSelectors.AccessibilityPerformDecrement, (nint)(delegate* unmanaged<nint, nint, byte>)&PerformDecrement, ReturnsBoolean),
        new(CocoaSelectors.AccessibilityStringForRange, (nint)(delegate* unmanaged<nint, nint, CocoaRange, nint>)&StringForRange, StringForRangeTypes),
        new(CocoaSelectors.AccessibilityRangeForLine, (nint)(delegate* unmanaged<nint, nint, long, CocoaRange>)&RangeForLine, RangeForLineTypes),
        new(CocoaSelectors.AccessibilityLineForIndex, (nint)(delegate* unmanaged<nint, nint, long, long>)&LineForIndex, LineForIndexTypes),
        new(CocoaSelectors.AccessibilityFrameForRange, (nint)(delegate* unmanaged<nint, nint, CocoaRange, CoreGraphicsRect>)&FrameForRange, FrameForRangeTypes),
        new(CocoaSelectors.AccessibilityVisibleCharacterRange, (nint)(delegate* unmanaged<nint, nint, CocoaRange>)&VisibleCharacterRange, ReturnsRange),
        new(CocoaSelectors.AccessibilitySelectedTextRange, (nint)(delegate* unmanaged<nint, nint, CocoaRange>)&SelectedTextRange, ReturnsRange),
        new(CocoaSelectors.AccessibilityNumberOfCharacters, (nint)(delegate* unmanaged<nint, nint, long>)&NumberOfCharacters, ReturnsInteger),
    ];

    /// <summary>The body of <c>accessibilityPerformPress</c>.</summary>
    /// <param name="element">The element.</param>
    /// <param name="selector">The selector.</param>
    /// <returns>1 when the action was triggered.</returns>
    [UnmanagedCallersOnly]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static byte PerformPress(nint element, nint selector) => Answer(element, ElementAction.Press);

    /// <summary>The body of <c>accessibilityPerformIncrement</c>.</summary>
    /// <param name="element">The element.</param>
    /// <param name="selector">The selector.</param>
    /// <returns>1 when the value moved.</returns>
    [UnmanagedCallersOnly]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static byte PerformIncrement(nint element, nint selector) => Answer(element, ElementAction.Increase);

    /// <summary>The body of <c>accessibilityPerformDecrement</c>.</summary>
    /// <param name="element">The element.</param>
    /// <param name="selector">The selector.</param>
    /// <returns>1 when the value moved.</returns>
    [UnmanagedCallersOnly]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static byte PerformDecrement(nint element, nint selector) => Answer(element, ElementAction.Decrease);

    /// <summary>The body of <c>accessibilityStringForRange:</c>.</summary>
    /// <param name="element">The element.</param>
    /// <param name="selector">The selector.</param>
    /// <param name="range">The range.</param>
    /// <returns>An autoreleased string, or nothing when the range is not inside the text.</returns>
    [UnmanagedCallersOnly]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static nint StringForRange(nint element, nint selector, CocoaRange range)
    {
        try
        {
            return MacElementTargets.Find(new(element)) is { } target ? target.Bridge.StringForRange(target.Id, range).ToPointer() : 0;
        }
        catch (Exception failure) when (failure is not (OutOfMemoryException or AccessViolationException))
        {
            Trace.TraceError("An accessibility text question failed: {0}", failure);
            return 0;
        }
    }

    /// <summary>The body of <c>accessibilityRangeForLine:</c>.</summary>
    /// <param name="element">The element.</param>
    /// <param name="selector">The selector.</param>
    /// <param name="line">The line, from 0.</param>
    /// <returns>The range, or none.</returns>
    [UnmanagedCallersOnly]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static CocoaRange RangeForLine(nint element, nint selector, long line) =>
        Ask(element, CocoaRange.None, line, MacTextQueries.RangeForLine);

    /// <summary>The body of <c>accessibilityLineForIndex:</c>.</summary>
    /// <param name="element">The element.</param>
    /// <param name="selector">The selector.</param>
    /// <param name="index">The index of a character.</param>
    /// <returns>The line.</returns>
    [UnmanagedCallersOnly]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static long LineForIndex(nint element, nint selector, long index) =>
        Ask(element, 0L, index, MacTextQueries.LineForIndex);

    /// <summary>The body of <c>accessibilityFrameForRange:</c>.</summary>
    /// <param name="element">The element.</param>
    /// <param name="selector">The selector.</param>
    /// <param name="range">The range.</param>
    /// <returns>The frame on the screen that encloses the characters.</returns>
    [UnmanagedCallersOnly]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static CoreGraphicsRect FrameForRange(nint element, nint selector, CocoaRange range)
    {
        try
        {
            return MacElementTargets.Find(new(element)) is { } target ? target.Bridge.FrameForRange(target.Id, range) : default;
        }
        catch (Exception failure) when (failure is not (OutOfMemoryException or AccessViolationException))
        {
            Trace.TraceError("An accessibility frame question failed: {0}", failure);
            return default;
        }
    }

    /// <summary>The body of <c>accessibilityVisibleCharacterRange</c>.</summary>
    /// <param name="element">The element.</param>
    /// <param name="selector">The selector.</param>
    /// <returns>The range of the whole text.</returns>
    [UnmanagedCallersOnly]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static CocoaRange VisibleCharacterRange(nint element, nint selector) =>
        Ask(element, default(CocoaRange), 0L, static (text, asked) => MacTextQueries.VisibleRange(text));

    /// <summary>The body of <c>accessibilitySelectedTextRange</c>.</summary>
    /// <param name="element">The element.</param>
    /// <param name="selector">The selector.</param>
    /// <returns>The selection, or an empty range at the caret.</returns>
    [UnmanagedCallersOnly]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static CocoaRange SelectedTextRange(nint element, nint selector)
    {
        try
        {
            return MacElementTargets.Find(new(element)) is { } target ? target.Bridge.SelectedTextRange(target.Id) : default;
        }
        catch (Exception failure) when (failure is not (OutOfMemoryException or AccessViolationException))
        {
            Trace.TraceError("An accessibility selection question failed: {0}", failure);
            return default;
        }
    }

    /// <summary>The body of <c>accessibilityNumberOfCharacters</c>.</summary>
    /// <param name="element">The element.</param>
    /// <param name="selector">The selector.</param>
    /// <returns>The length of the text.</returns>
    [UnmanagedCallersOnly]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static long NumberOfCharacters(nint element, nint selector) =>
        Ask(element, 0L, 0L, static (text, asked) => text.Length);

    /// <summary>Runs an action the element's node offers.</summary>
    /// <param name="element">The element.</param>
    /// <param name="action">What to do.</param>
    /// <returns>1 when it was triggered.</returns>
    private static byte Answer(nint element, ElementAction action)
    {
        try
        {
            return MacElementTargets.Find(new(element)) is { } target && Perform(target, action) ? (byte)1 : (byte)0;
        }
        catch (Exception failure) when (failure is not (OutOfMemoryException or AccessViolationException))
        {
            Trace.TraceError("An accessibility action failed: {0}", failure);
            return 0;
        }
    }

    /// <summary>Carries out an action on the node of an element's target.</summary>
    /// <param name="target">The target.</param>
    /// <param name="action">The action.</param>
    /// <returns>Whether it was triggered.</returns>
    private static bool Perform(MacElementTarget target, ElementAction action) => action switch
    {
        ElementAction.Press => target.Bridge.Press(target.Id),
        ElementAction.Increase => target.Bridge.Step(target.Id, true),
        _ => target.Bridge.Step(target.Id, false),
    };

    /// <summary>Answers a question about the text of the element's node.</summary>
    /// <typeparam name="T">The answer's type.</typeparam>
    /// <param name="element">The element.</param>
    /// <param name="whenNone">The answer when the element has no text.</param>
    /// <param name="asked">The number the question carries.</param>
    /// <param name="question">Reads the answer from the text.</param>
    /// <returns>The answer.</returns>
    private static T Ask<T>(nint element, T whenNone, long asked, Func<string, long, T> question)
    {
        try
        {
            return MacElementTargets.Find(new(element)) is { } target && target.Bridge.TextOf(target.Id) is { } text ? question(text, asked) : whenNone;
        }
        catch (Exception failure) when (failure is not (OutOfMemoryException or AccessViolationException))
        {
            Trace.TraceError("An accessibility text question failed: {0}", failure);
            return whenNone;
        }
    }
}
