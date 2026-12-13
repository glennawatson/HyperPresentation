// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using HyperPresentation.Controls.Generator.Pooling;

namespace HyperPresentation.Controls.Generator.Tests;

/// <summary>Checks the rented text builder the generator writes source with.</summary>
public sealed class PooledStringBuilderTests
{
    /// <summary>A capacity smaller than what the tests write, so the builder grows.</summary>
    private const int Small = 4;

    /// <summary>Where the word "part" starts in "a-part-b".</summary>
    private const int PartStart = 2;

    /// <summary>The length of the word "part".</summary>
    private const int PartLength = 4;

    /// <summary>Verifies that numbers are written as their invariant decimal text, at the edges of the range too.</summary>
    /// <param name="value">The number.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(0)]
    [Arguments(7)]
    [Arguments(-42)]
    [Arguments(int.MaxValue)]
    [Arguments(int.MinValue)]
    public async Task Append_WritesNumbers(int value)
    {
        using var text = new PooledStringBuilder(Small);

        await Assert.That(text.Append(value).ToString()).IsEqualTo(value.ToString(CultureInfo.InvariantCulture));
    }

    /// <summary>Verifies that text, parts of strings, characters, lines and joined items all land in order as the builder grows.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Append_GrowsAndKeepsOrder()
    {
        var text = new PooledStringBuilder(Small);
        _ = text.Append("first").Append(string.Empty).Append((string?)null).Append(' ').Append("a-part-b", PartStart, PartLength).AppendLine().AppendLine("x")
            .AppendJoined(", ", ["one", "two", "three"]).AppendJoined(";", []);

        await Assert.That(text.Length).IsEqualTo("first part\nx\none, two, three".Length);
        await Assert.That(text.ToStringAndReturn()).IsEqualTo("first part\nx\none, two, three");
        await Assert.That(text.ToString()).IsEmpty();
        text.Dispose();
    }

    /// <summary>Verifies that an empty builder makes the empty string.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ToString_OfNothingIsEmpty()
    {
        using var text = new PooledStringBuilder();

        await Assert.That(text.ToString()).IsSameReferenceAs(string.Empty);
    }
}
