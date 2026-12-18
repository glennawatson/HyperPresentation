// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Testing;
using HyperPresentation.Text.Fonts;

namespace HyperPresentation.Text.Tests;

/// <summary>Gives table ranges any offset, length and data length, including numbers that overflow an int.</summary>
public sealed class TableRangeFuzzTests
{
    /// <summary>The most bytes of generated font data.</summary>
    private const int MostBytes = 12;

    /// <summary>Gets offsets and lengths of every size a font table can claim, and some it cannot.</summary>
    private static Gen<long> Claims { get; } = Gen.Frequency(
        (FuzzCounts.Common, Gen.Long[-1, MostBytes + 1]),
        (FuzzCounts.Rare, Gen.OneOf(long.MinValue, long.MaxValue, int.MinValue, int.MaxValue, (long)int.MaxValue + 1, uint.MaxValue)));

    /// <summary>Verifies a clamped range is empty, or lies wholly inside the data and is as long as the claim allows.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyClaim_ClampsToTheDataOrIsEmpty()
    {
        var cases = new CaseCount();
        Gen.Select(Claims, Claims, Gen.Int[0, MostBytes]).Sample(
            (offset, length, dataLength) =>
            {
                _ = cases.Add();
                var range = TableRange.Clamp(offset, length, dataLength);
                var wanted = offset < 0 || offset >= dataLength || length <= 0;
                return wanted
                    ? range == default && range.IsEmpty
                    : range.Offset == offset && range.Length == Math.Min(length, dataLength - offset) && range.Offset + range.Length <= dataLength && !range.IsEmpty;
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Verifies a range reads its bytes from the data when it lies inside it, and is refused as a bad font when it does not.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyRange_ReadsItsBytesOrIsRefusedAsABadFont()
    {
        var cases = new CaseCount();
        Gen.Select(Gen.Byte.Array[0, MostBytes], FuzzValues.Int, FuzzValues.Int).Sample(
            (data, offset, length) =>
            {
                _ = cases.Add();
                var valid = offset >= 0 && length >= 0 && offset <= data.Length && length <= data.Length - offset;
                try
                {
                    var read = new TableRange(offset, length).Of(data);
                    return valid && read.SequenceEqual(data.AsSpan(offset, length));
                }
                catch (FontFormatException)
                {
                    return !valid;
                }
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Verifies a range is empty exactly when its length is not above zero, and is equal to a copy of itself.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyRange_IsEmptyOnlyWithoutLength()
    {
        var cases = new CaseCount();
        Gen.Select(FuzzValues.Int, FuzzValues.Int).Sample(
            (offset, length) =>
            {
                _ = cases.Add();
                var range = new TableRange(offset, length);
                var copy = range with { };
                return range.IsEmpty == (length <= 0) && range == copy && range.GetHashCode() == copy.GetHashCode();
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }
}
