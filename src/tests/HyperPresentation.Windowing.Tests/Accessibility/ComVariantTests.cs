// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.Versioning;
using HyperPresentation.Platform.Windows.Accessibility.Uia;

namespace HyperPresentation.Windowing.Tests.Accessibility;

/// <summary>
/// Checks the variant a provider hands to UI Automation. It is plain managed memory, so these run on every system; the class carries the
/// Windows annotation only because the assembly it tests does.
/// </summary>
[SupportedOSPlatform("windows")]
public sealed class ComVariantTests
{
    /// <summary>The variant type of a 32 bit integer.</summary>
    private const ushort Int32Type = 3;

    /// <summary>The variant type of a double.</summary>
    private const ushort DoubleType = 5;

    /// <summary>The variant type of a string.</summary>
    private const ushort StringType = 8;

    /// <summary>The variant type of a boolean.</summary>
    private const ushort BooleanType = 11;

    /// <summary>The variant type of an interface pointer.</summary>
    private const ushort UnknownType = 13;

    /// <summary>The value of the integer used.</summary>
    private const int Number = 42;

    /// <summary>The value of the double used.</summary>
    private const double Fraction = 2.5;

    /// <summary>The fake interface pointer used.</summary>
    private const long Pointer = 0x1000;

    /// <summary>Verifies that each constructor sets the variant type and keeps its value.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Constructors_SetTheTypeAndValue()
    {
        await Assert.That(ComVariantReader.TypeOf(ComVariant.FromInt32(Number))).IsEqualTo(Int32Type);
        await Assert.That(ComVariantReader.DataOf(ComVariant.FromInt32(Number))).IsEqualTo((long)Number);
        await Assert.That(ComVariantReader.TypeOf(ComVariant.FromBoolean(true))).IsEqualTo(BooleanType);
        await Assert.That(ComVariantReader.DataOf(ComVariant.FromBoolean(true))).IsEqualTo(-1L);
        await Assert.That(ComVariantReader.DataOf(ComVariant.FromBoolean(false))).IsEqualTo(0L);
        await Assert.That(ComVariantReader.TypeOf(ComVariant.FromDouble(Fraction))).IsEqualTo(DoubleType);
        await Assert.That(BitConverter.Int64BitsToDouble(ComVariantReader.DataOf(ComVariant.FromDouble(Fraction)))).IsEqualTo(Fraction);
        await Assert.That(ComVariantReader.TypeOf(ComVariant.FromUnknown((nint)Pointer))).IsEqualTo(UnknownType);
        await Assert.That(ComVariantReader.DataOf(ComVariant.FromUnknown((nint)Pointer))).IsEqualTo(Pointer);
    }

    /// <summary>Verifies that a string variant holds the string and that freeing it, or freeing any other kind, is safe.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task StringVariant_HoldsTheStringUntilFreed()
    {
        var text = ComVariant.FromString("spoken");

        await Assert.That(ComVariantReader.TypeOf(text)).IsEqualTo(StringType);
        await Assert.That(ComVariantReader.StringOf(text)).IsEqualTo("spoken");

        text.Free();
        ComVariant.FromInt32(Number).Free();
        default(ComVariant).Free();
    }

    /// <summary>Verifies that variants are equal when their type and data are and that the operators and hash agree.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Equality_ComparesTypeAndData()
    {
        var number = ComVariant.FromInt32(Number);
        var same = ComVariant.FromInt32(Number);
        var other = ComVariant.FromInt32(Number + 1);

        await Assert.That(number == same).IsTrue();
        await Assert.That(number != other).IsTrue();
        await Assert.That(number.Equals(same)).IsTrue();
        await Assert.That(number.Equals((object)same)).IsTrue();
        await Assert.That(number.Equals((object)Number)).IsFalse();
        await Assert.That(number.GetHashCode()).IsEqualTo(same.GetHashCode());
        await Assert.That(number == ComVariant.FromBoolean(true)).IsFalse();
    }
}
