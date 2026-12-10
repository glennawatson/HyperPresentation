// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Platform.Linux.X11;

/// <summary>Reads window properties, copying each value out of Xlib's memory so nothing native outlives the read.</summary>
internal static unsafe class X11Property
{
    /// <summary>The format of a property whose elements are C longs.</summary>
    private const int LongFormat = 32;

    /// <summary>The bits in a byte.</summary>
    private const int BitsPerByte = 8;

    /// <summary>Reads a property of a window.</summary>
    /// <param name="display">The display.</param>
    /// <param name="window">The window.</param>
    /// <param name="property">The property atom.</param>
    /// <param name="length">How much to read, in 32-bit units.</param>
    /// <param name="delete">Whether the property is removed once read.</param>
    /// <param name="requestType">The type wanted, or 0 for any.</param>
    /// <returns>The value, or <see langword="null"/> when the window does not have the property or does not exist.</returns>
    internal static X11PropertyValue? Read(nint display, nint window, nint property, nint length, bool delete, nint requestType)
    {
        nint type;
        nuint count;
        nuint remaining;
        byte* data;
        int bits;
        var read = NativeMethods.XGetWindowProperty(display, window, property, 0, length, delete ? 1 : 0, requestType, &type, &bits, &count, &remaining, &data);

        if (!Succeeded(read, (nint)data))
        {
            return null;
        }

        var elementSize = bits == LongFormat ? sizeof(nint) : bits / BitsPerByte;
        var value = new ReadOnlySpan<byte>(data, (int)count * elementSize).ToArray();
        _ = NativeMethods.XFree(data);
        return new(bits, value);
    }

    /// <summary>Tells whether a property read gave a value.</summary>
    /// <param name="read">What XGetWindowProperty returned: 0 when the request succeeded.</param>
    /// <param name="data">The value's address, 0 when the window does not have the property.</param>
    /// <returns><see langword="true"/> when there is a value to copy.</returns>
    /// <remarks>
    /// A failed request may leave the outputs unset, so its address is not looked at. Whether Xlib reports a failed request through
    /// its result depends on the error handler installed for the whole process, so the rule is tested here rather than through a server.
    /// </remarks>
    internal static bool Succeeded(int read, nint data) => read == 0 && data != 0;
}
