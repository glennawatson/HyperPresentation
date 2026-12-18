// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Rendering.Metal.ObjectiveC;

/// <summary>
/// Turns the UTF-8 names of selectors, classes, fields and type encodings into the C strings the Objective-C runtime reads. A UTF-8
/// literal such as <c>"commit"u8</c> has no terminator inside its span, so the name is copied with one onto the stack.
/// </summary>
public static class ObjectiveCNames
{
    /// <summary>The most bytes a name may have, terminator included, which no selector, class or type encoding here comes near.</summary>
    /// <remarks>Internal: it sizes this assembly's <c>stackalloc</c> buffers, and a public constant would be copied into callers that pass their own.</remarks>
    internal const int MostBytes = 256;

    /// <summary>Copies a name and its terminating zero.</summary>
    /// <param name="name">The name, without a terminator.</param>
    /// <param name="destination">Receives the name and a zero; it needs one byte more than the name.</param>
    /// <returns>The name with its terminator, a slice of <paramref name="destination"/>.</returns>
    /// <exception cref="ArgumentException">The name is empty, holds a zero byte or does not fit.</exception>
    public static ReadOnlySpan<byte> Terminate(ReadOnlySpan<byte> name, Span<byte> destination)
    {
        if (name.IsEmpty || name.Contains((byte)0))
        {
            throw new ArgumentException("An Objective-C name is not empty and holds no zero byte.", nameof(name));
        }

        if (name.Length >= destination.Length)
        {
            throw new ArgumentException($"An Objective-C name has fewer than {destination.Length} bytes.", nameof(name));
        }

        name.CopyTo(destination);
        destination[name.Length] = 0;
        return destination[..(name.Length + 1)];
    }
}
