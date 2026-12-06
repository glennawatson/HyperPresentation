// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using HyperPresentation.Platform.Windows.Accessibility.Uia;

namespace HyperPresentation.Windowing.Tests.Accessibility;

/// <summary>Reads what a provider property value holds, which the value itself keeps private.</summary>
[SupportedOSPlatform("windows")]
internal static class ComVariantReader
{
    /// <summary>The offset of the data in a variant.</summary>
    private const int DataOffset = 8;

    /// <summary>The variant type of a string.</summary>
    private const ushort StringType = 8;

    /// <summary>Gets the variant type of a value, where zero means it holds nothing.</summary>
    /// <param name="value">The value.</param>
    /// <returns>The type.</returns>
    internal static ushort TypeOf(ComVariant value) => Unsafe.As<ComVariant, ushort>(ref value);

    /// <summary>Gets the 64 bits of data a value holds.</summary>
    /// <param name="value">The value.</param>
    /// <returns>The data.</returns>
    internal static long DataOf(ComVariant value) => Unsafe.ReadUnaligned<long>(ref Unsafe.Add(ref Unsafe.As<ComVariant, byte>(ref value), DataOffset));

    /// <summary>Gets the text a string value holds.</summary>
    /// <param name="value">The value.</param>
    /// <returns>The text, or <see langword="null"/> when the value is not a string.</returns>
    internal static string? StringOf(ComVariant value) => TypeOf(value) == StringType ? Marshal.PtrToStringBSTR((nint)DataOf(value)) : null;
}
