// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace HyperPresentation.Windowing.Tests.Accessibility;

/// <summary>Reads and releases the one dimensional arrays a provider hands to UI Automation.</summary>
[SupportedOSPlatform("windows")]
internal static class SafeArrayReader
{
    /// <summary>Gets the number of elements in an array.</summary>
    /// <param name="array">The array.</param>
    /// <returns>The count.</returns>
    internal static int CountOf(nint array)
    {
        Marshal.ThrowExceptionForHR(NativeMethods.SafeArrayGetUBound(array, 1, out var bound));
        return bound + 1;
    }

    /// <summary>Reads an array of 32 bit integers and releases it.</summary>
    /// <param name="array">The array.</param>
    /// <returns>The integers.</returns>
    internal static int[] TakeInt32s(nint array)
    {
        var values = new int[CountOf(array)];
        if (values.Length > 0)
        {
            Marshal.ThrowExceptionForHR(NativeMethods.SafeArrayAccessData(array, out var data));
            Marshal.Copy(data, values, 0, values.Length);
            _ = NativeMethods.SafeArrayUnaccessData(array);
        }

        Release(array);
        return values;
    }

    /// <summary>Reads an array of doubles and releases it.</summary>
    /// <param name="array">The array.</param>
    /// <returns>The doubles.</returns>
    internal static double[] TakeDoubles(nint array)
    {
        var values = new double[CountOf(array)];
        if (values.Length > 0)
        {
            Marshal.ThrowExceptionForHR(NativeMethods.SafeArrayAccessData(array, out var data));
            Marshal.Copy(data, values, 0, values.Length);
            _ = NativeMethods.SafeArrayUnaccessData(array);
        }

        Release(array);
        return values;
    }

    /// <summary>Releases an array.</summary>
    /// <param name="array">The array.</param>
    internal static void Release(nint array) => Marshal.ThrowExceptionForHR(NativeMethods.SafeArrayDestroy(array));
}
