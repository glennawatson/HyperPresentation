// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using HyperPresentation.Rendering.Metal.Interop;

namespace HyperPresentation.Rendering.Metal.ObjectiveC;

/// <summary>
/// Sends Objective-C messages whose arguments and results are objects, selectors, integers, <c>BOOL</c> values, doubles and sizes:
/// one overload for each shape of method, each a direct <c>objc_msgSend</c> call typed for that shape, so nothing is boxed, nothing is
/// variadic and nothing allocates. A message to <see cref="ObjectiveCObject.None"/> does nothing and returns zero, as in Objective-C.
/// The caller picks the overload that matches the method's declaration; a mismatch is undefined behaviour in native code, as it is
/// when C casts <c>objc_msgSend</c> to the wrong type.
/// </summary>
public static class ObjectiveCMessages
{
    /// <summary>The <c>BOOL</c> value <c>YES</c>.</summary>
    private const byte Yes = 1;

    /// <summary>The <c>BOOL</c> value <c>NO</c>.</summary>
    private const byte No = 0;

    /// <summary>Sends a message with no arguments that returns an object.</summary>
    /// <param name="receiver">The object.</param>
    /// <param name="selector">The selector.</param>
    /// <returns>The result.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ObjectiveCObject Send(ObjectiveCObject receiver, ObjectiveCSelector selector) =>
        new(NativeMethods.Send(receiver.ToPointer(), selector.ToPointer()));

    /// <summary>Sends a message with an object that returns an object.</summary>
    /// <param name="receiver">The object.</param>
    /// <param name="selector">The selector.</param>
    /// <param name="argument">The argument.</param>
    /// <returns>The result.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ObjectiveCObject Send(ObjectiveCObject receiver, ObjectiveCSelector selector, ObjectiveCObject argument) =>
        new(NativeMethods.Send(receiver.ToPointer(), selector.ToPointer(), argument.ToPointer()));

    /// <summary>Sends a message with two objects that returns an object.</summary>
    /// <param name="receiver">The object.</param>
    /// <param name="selector">The selector.</param>
    /// <param name="first">The first argument.</param>
    /// <param name="second">The second argument.</param>
    /// <returns>The result.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ObjectiveCObject Send(ObjectiveCObject receiver, ObjectiveCSelector selector, ObjectiveCObject first, ObjectiveCObject second) =>
        new(NativeMethods.Send(receiver.ToPointer(), selector.ToPointer(), first.ToPointer(), second.ToPointer()));

    /// <summary>Sends a message with an object, a selector and an object that returns an object, such as <c>initWithTitle:action:keyEquivalent:</c>.</summary>
    /// <param name="receiver">The object.</param>
    /// <param name="selector">The selector.</param>
    /// <param name="first">The first argument.</param>
    /// <param name="second">The selector argument.</param>
    /// <param name="third">The third argument.</param>
    /// <returns>The result.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ObjectiveCObject Send(ObjectiveCObject receiver, ObjectiveCSelector selector, ObjectiveCObject first, ObjectiveCSelector second, ObjectiveCObject third) =>
        new(NativeMethods.Send(receiver.ToPointer(), selector.ToPointer(), first.ToPointer(), second.ToPointer(), third.ToPointer()));

    /// <summary>Sends a message with an object and an error out parameter that returns an object, such as <c>newRenderPipelineStateWithDescriptor:error:</c>.</summary>
    /// <param name="receiver">The object.</param>
    /// <param name="selector">The selector.</param>
    /// <param name="argument">The argument.</param>
    /// <param name="error">Receives the autoreleased error, or none.</param>
    /// <returns>The result.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ObjectiveCObject Send(ObjectiveCObject receiver, ObjectiveCSelector selector, ObjectiveCObject argument, out ObjectiveCObject error)
    {
        var result = NativeMethods.Send(receiver.ToPointer(), selector.ToPointer(), argument.ToPointer(), out var errorHandle);
        error = new(errorHandle);
        return new(result);
    }

    /// <summary>Sends a message with two objects and an error out parameter that returns an object, such as <c>newLibraryWithSource:options:error:</c>.</summary>
    /// <param name="receiver">The object.</param>
    /// <param name="selector">The selector.</param>
    /// <param name="first">The first argument.</param>
    /// <param name="second">The second argument.</param>
    /// <param name="error">Receives the autoreleased error, or none.</param>
    /// <returns>The result.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ObjectiveCObject Send(ObjectiveCObject receiver, ObjectiveCSelector selector, ObjectiveCObject first, ObjectiveCObject second, out ObjectiveCObject error)
    {
        var result = NativeMethods.Send(receiver.ToPointer(), selector.ToPointer(), first.ToPointer(), second.ToPointer(), out var errorHandle);
        error = new(errorHandle);
        return new(result);
    }

    /// <summary>Sends a message with an unsigned integer that returns an object, such as <c>objectAtIndexedSubscript:</c>.</summary>
    /// <param name="receiver">The object.</param>
    /// <param name="selector">The selector.</param>
    /// <param name="argument">The argument.</param>
    /// <returns>The result.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ObjectiveCObject Send(ObjectiveCObject receiver, ObjectiveCSelector selector, nuint argument) =>
        new(NativeMethods.SendUnsigned(receiver.ToPointer(), selector.ToPointer(), argument));

    /// <summary>Sends a message with two unsigned integers that returns an object, such as <c>newBufferWithLength:options:</c>.</summary>
    /// <param name="receiver">The object.</param>
    /// <param name="selector">The selector.</param>
    /// <param name="first">The first argument.</param>
    /// <param name="second">The second argument.</param>
    /// <returns>The result.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ObjectiveCObject Send(ObjectiveCObject receiver, ObjectiveCSelector selector, nuint first, nuint second) =>
        new(NativeMethods.SendUnsigned(receiver.ToPointer(), selector.ToPointer(), first, second));

    /// <summary>Sends a message with no arguments and no result.</summary>
    /// <param name="receiver">The object.</param>
    /// <param name="selector">The selector.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void SendVoid(ObjectiveCObject receiver, ObjectiveCSelector selector) =>
        NativeMethods.SendVoid(receiver.ToPointer(), selector.ToPointer());

    /// <summary>Sends a message with an object and no result.</summary>
    /// <param name="receiver">The object.</param>
    /// <param name="selector">The selector.</param>
    /// <param name="argument">The argument.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void SendVoid(ObjectiveCObject receiver, ObjectiveCSelector selector, ObjectiveCObject argument) =>
        NativeMethods.SendVoid(receiver.ToPointer(), selector.ToPointer(), argument.ToPointer());

    /// <summary>Sends a message with a selector and no result, such as <c>setAction:</c>.</summary>
    /// <param name="receiver">The object.</param>
    /// <param name="selector">The selector.</param>
    /// <param name="argument">The selector argument.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void SendVoid(ObjectiveCObject receiver, ObjectiveCSelector selector, ObjectiveCSelector argument) =>
        NativeMethods.SendVoid(receiver.ToPointer(), selector.ToPointer(), argument.ToPointer());

    /// <summary>Sends a message with two objects and no result.</summary>
    /// <param name="receiver">The object.</param>
    /// <param name="selector">The selector.</param>
    /// <param name="first">The first argument.</param>
    /// <param name="second">The second argument.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void SendVoid(ObjectiveCObject receiver, ObjectiveCSelector selector, ObjectiveCObject first, ObjectiveCObject second) =>
        NativeMethods.SendVoid(receiver.ToPointer(), selector.ToPointer(), first.ToPointer(), second.ToPointer());

    /// <summary>Sends a message with an <c>NSUInteger</c> and no result, such as the setter of an enum property.</summary>
    /// <param name="receiver">The object.</param>
    /// <param name="selector">The selector.</param>
    /// <param name="argument">The argument.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void SendVoid(ObjectiveCObject receiver, ObjectiveCSelector selector, nuint argument) =>
        NativeMethods.SendVoidUnsigned(receiver.ToPointer(), selector.ToPointer(), argument);

    /// <summary>Sends a message with an <c>NSInteger</c> and no result, such as <c>setTag:</c>. It travels in the same register as an unsigned integer.</summary>
    /// <param name="receiver">The object.</param>
    /// <param name="selector">The selector.</param>
    /// <param name="argument">The argument.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void SendVoid(ObjectiveCObject receiver, ObjectiveCSelector selector, nint argument) =>
        NativeMethods.SendVoidUnsigned(receiver.ToPointer(), selector.ToPointer(), (nuint)argument);

    /// <summary>Sends a message with a <c>BOOL</c> and no result.</summary>
    /// <param name="receiver">The object.</param>
    /// <param name="selector">The selector.</param>
    /// <param name="argument">The argument.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void SendVoid(ObjectiveCObject receiver, ObjectiveCSelector selector, bool argument) =>
        NativeMethods.SendVoidBoolean(receiver.ToPointer(), selector.ToPointer(), argument ? Yes : No);

    /// <summary>Sends a message with a <c>double</c> and no result, such as <c>setContentsScale:</c>.</summary>
    /// <param name="receiver">The object.</param>
    /// <param name="selector">The selector.</param>
    /// <param name="argument">The argument.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void SendVoid(ObjectiveCObject receiver, ObjectiveCSelector selector, double argument) =>
        NativeMethods.SendVoidDouble(receiver.ToPointer(), selector.ToPointer(), argument);

    /// <summary>Sends a message with a <c>CGSize</c> and no result, such as <c>setDrawableSize:</c> or <c>setContentSize:</c>.</summary>
    /// <param name="receiver">The object.</param>
    /// <param name="selector">The selector.</param>
    /// <param name="size">The size.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void SendVoid(ObjectiveCObject receiver, ObjectiveCSelector selector, CoreGraphicsSize size) =>
        NativeMethods.SendVoidSize(receiver.ToPointer(), selector.ToPointer(), size);

    /// <summary>Sends a message with no arguments that returns an <c>NSUInteger</c>.</summary>
    /// <param name="receiver">The object.</param>
    /// <param name="selector">The selector.</param>
    /// <returns>The result.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static nuint SendUnsigned(ObjectiveCObject receiver, ObjectiveCSelector selector) =>
        NativeMethods.SendUnsigned(receiver.ToPointer(), selector.ToPointer());

    /// <summary>Sends a message with no arguments that returns an <c>NSInteger</c>, which comes back in the same register as an unsigned one.</summary>
    /// <param name="receiver">The object.</param>
    /// <param name="selector">The selector.</param>
    /// <returns>The result.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static nint SendInteger(ObjectiveCObject receiver, ObjectiveCSelector selector) =>
        (nint)NativeMethods.SendUnsigned(receiver.ToPointer(), selector.ToPointer());

    /// <summary>Sends a message with no arguments that returns a <c>BOOL</c>.</summary>
    /// <param name="receiver">The object.</param>
    /// <param name="selector">The selector.</param>
    /// <returns>The result.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool SendBoolean(ObjectiveCObject receiver, ObjectiveCSelector selector) =>
        NativeMethods.SendBoolean(receiver.ToPointer(), selector.ToPointer()) != No;

    /// <summary>Sends a message with an object that returns a <c>BOOL</c>, such as <c>isKindOfClass:</c>.</summary>
    /// <param name="receiver">The object.</param>
    /// <param name="selector">The selector.</param>
    /// <param name="argument">The argument.</param>
    /// <returns>The result.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool SendBoolean(ObjectiveCObject receiver, ObjectiveCSelector selector, ObjectiveCObject argument) =>
        NativeMethods.SendBoolean(receiver.ToPointer(), selector.ToPointer(), argument.ToPointer()) != No;

    /// <summary>Sends a message with no arguments that returns a <c>double</c>, such as <c>backingScaleFactor</c>.</summary>
    /// <param name="receiver">The object.</param>
    /// <param name="selector">The selector.</param>
    /// <returns>The result.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static double SendDouble(ObjectiveCObject receiver, ObjectiveCSelector selector) =>
        NativeMethods.SendDouble(receiver.ToPointer(), selector.ToPointer());
}
