// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Testing;

namespace HyperPresentation.Text.Tests;

/// <summary>Gives width keys made of text still in a buffer any text and style.</summary>
public sealed class TextWidthSpanKeyFuzzTests
{
    /// <summary>The most characters of padding around the text in its buffer.</summary>
    private const int Padding = 3;

    /// <summary>Verifies a key shows exactly the text of the part of the buffer it was made from, with its style.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyBufferPart_IsShownAsItsText()
    {
        var cases = new CaseCount();
        Gen.Select(FuzzNumbers.Word, Gen.Int[0, Padding], Gen.Int[0, Padding], TextStyleFuzzTests.Styles).Sample(
            (text, before, after, style) =>
            {
                _ = cases.Add();
                var buffer = $"{string.Empty.PadLeft(before, '<')}{text}{string.Empty.PadRight(after, '>')}";
                var key = new TextWidthSpanKey(buffer.AsSpan(before, text.Length), style);
                return key.Text.SequenceEqual(text) && key.Style == style
                    && TextKeyComparer.Instance.Equals(key, new(text, style));
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }
}
