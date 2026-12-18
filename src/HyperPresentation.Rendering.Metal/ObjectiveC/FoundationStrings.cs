// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using HyperPresentation.Rendering.Metal.Interop;

namespace HyperPresentation.Rendering.Metal.ObjectiveC;

/// <summary>
/// Makes and reads <c>NSString</c> objects through Core Foundation's <c>CFString</c>, which is toll-free bridged to <c>NSString</c>
/// (https://developer.apple.com/documentation/corefoundation/cfstring). Both sides hold UTF-16 code units, so text is copied as it is,
/// with no conversion and no managed object besides the result.
/// </summary>
public static class FoundationStrings
{
    /// <summary>Makes an <c>NSString</c> holding a copy of some text.</summary>
    /// <param name="holds">Gives the string back when the reference is disposed.</param>
    /// <param name="text">The text.</param>
    /// <returns>The string, which the caller owns, or <see langword="null"/> when Core Foundation made none.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ObjectiveCReference? Create(IObjectiveCHolds holds, ReadOnlySpan<char> text) =>
        ObjectiveCReference.Adopt(holds, NativeMethods.StringCreate(0, MemoryMarshal.Cast<char, ushort>(text), text.Length));

    /// <summary>Sends a message whose one argument is an <c>NSString</c> made from some text for the call, and given back after it.</summary>
    /// <param name="holds">Gives the string back.</param>
    /// <param name="receiver">The object.</param>
    /// <param name="selector">The selector, of a method that copies or retains the string if it keeps it, as Cocoa's setters do.</param>
    /// <param name="text">The text.</param>
    public static void SendVoid(IObjectiveCHolds holds, ObjectiveCObject receiver, ObjectiveCSelector selector, ReadOnlySpan<char> text)
    {
        using var value = Create(holds, text);
        ObjectiveCMessages.SendVoid(receiver, selector, ObjectiveCReference.ObjectOf(value));
    }

    /// <summary>Sends a message whose one argument is an <c>NSString</c> made from some text for the call, and returns its object result.</summary>
    /// <param name="holds">Gives the string back.</param>
    /// <param name="receiver">The object.</param>
    /// <param name="selector">The selector, of a method that copies or retains the string if it keeps it.</param>
    /// <param name="text">The text.</param>
    /// <returns>The result, owned as the method's name says.</returns>
    public static ObjectiveCObject Send(IObjectiveCHolds holds, ObjectiveCObject receiver, ObjectiveCSelector selector, ReadOnlySpan<char> text)
    {
        using var value = Create(holds, text);
        return ObjectiveCMessages.Send(receiver, selector, ObjectiveCReference.ObjectOf(value));
    }

    /// <summary>Reads an <c>NSString</c> into a managed string.</summary>
    /// <param name="text">The string, or none.</param>
    /// <returns>The text; empty for none.</returns>
    public static string Read(ObjectiveCObject text)
    {
        var length = text.IsNone ? 0 : NativeMethods.StringLength(text.ToPointer());
        return length <= 0
            ? string.Empty
            : string.Create((int)length, text.ToPointer(), static (characters, handle) =>
                NativeMethods.StringCharacters(handle, new(0, characters.Length), MemoryMarshal.Cast<char, ushort>(characters)));
    }

    /// <summary>Reads the start of an <c>NSString</c> into a buffer, so short text such as a key press's characters is read without allocating.</summary>
    /// <param name="text">The string, or none.</param>
    /// <param name="buffer">Receives the code units.</param>
    /// <returns>The code units read: the whole string when it fits, else as many as fit.</returns>
    public static ReadOnlySpan<char> Read(ObjectiveCObject text, Span<char> buffer)
    {
        var length = text.IsNone ? 0 : (int)Math.Min(NativeMethods.StringLength(text.ToPointer()), buffer.Length);
        if (length <= 0)
        {
            return [];
        }

        var read = buffer[..length];
        NativeMethods.StringCharacters(text.ToPointer(), new(0, length), MemoryMarshal.Cast<char, ushort>(read));
        return read;
    }
}
