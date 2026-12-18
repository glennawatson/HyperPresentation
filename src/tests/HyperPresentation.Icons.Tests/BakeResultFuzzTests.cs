// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;

namespace HyperPresentation.Icons.Tests;

/// <summary>Checks that the result of a bake keeps what it is given, and that a failed one never carries bytes.</summary>
public sealed class BakeResultFuzzTests
{
    /// <summary>The most bytes of a baked icon generated.</summary>
    private const int MostBytes = 16;

    /// <summary>Fuzzes construction: the result holds the result, the bytes and the message given, and deconstructs to them.</summary>
    [Test]
    [Category("Fuzz")]
    public void New_AnyParts_AreKeptAndDeconstructed() =>
        Gen.Select(Gen.Int, Gen.Byte.Array[0, MostBytes], Gen.String).Sample(
            static (number, bytes, message) =>
            {
                var status = (BakeStatus)number;
                var result = new BakeResult(status, bytes, message);
                var (deconstructedStatus, deconstructedBytes, deconstructedMessage) = result;
                if (result.Status != status || result.Bytes != bytes || result.Message != message
                    || deconstructedStatus != status || deconstructedBytes != bytes || deconstructedMessage != message)
                {
                    throw new InvalidOperationException("The result changed what it was given.");
                }
            },
            iter: FuzzCounts.Iterations);

    /// <summary>Fuzzes failures: whatever the status and message, a failed result has no bytes and keeps both.</summary>
    [Test]
    [Category("Fuzz")]
    public void Failed_AnyStatusAndMessage_HasNoBytesAndKeepsBoth() =>
        Gen.Select(Gen.Int, Gen.String).Sample(
            static (number, message) =>
            {
                var status = (BakeStatus)number;
                var result = BakeResult.Failed(status, message);
                if (result.Status != status || result.Message != message || result.Bytes.Length != 0)
                {
                    throw new InvalidOperationException("The failed result carries bytes or changed what it was given.");
                }
            },
            iter: FuzzCounts.Iterations);

    /// <summary>Fuzzes equality: a result equals its copy, and equals another exactly when the status, the very same bytes and the message are.</summary>
    [Test]
    [Category("Fuzz")]
    public void Equals_AnyTwoResults_AreEqualExactlyWhenEveryPartIs() =>
        Gen.Select(Gen.Enum<BakeStatus>(), Gen.String, Gen.Enum<BakeStatus>(), Gen.String, Gen.Bool).Sample(
            static (status, message, otherStatus, otherMessage, copy) =>
            {
                var first = BakeResult.Failed(status, message);
                var second = copy ? first with { } : BakeResult.Failed(otherStatus, otherMessage);
                var expected = first.Status == second.Status && first.Message == second.Message && first.Bytes == second.Bytes;
                if (first.Equals(second) != expected || (first == second) != expected || (first != second) == expected || (expected && first.GetHashCode() != second.GetHashCode()))
                {
                    throw new InvalidOperationException("Equality does not follow the parts.");
                }
            },
            iter: FuzzCounts.Iterations);
}
