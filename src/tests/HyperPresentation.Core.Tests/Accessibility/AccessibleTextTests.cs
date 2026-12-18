// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Core.Accessibility;
using HyperPresentation.Testing;

namespace HyperPresentation.Core.Tests.Accessibility;

/// <summary>Checks the text an element gives a screen reader, with its caret and selection.</summary>
public sealed class AccessibleTextTests
{
    /// <summary>The text of the example tests.</summary>
    private const string Words = "Some words";

    /// <summary>The caret offset of the example tests.</summary>
    private const int Caret = 4;

    /// <summary>The offset where the example selection starts.</summary>
    private const int SelectionStart = 5;

    /// <summary>The offset just after the example selection.</summary>
    private const int SelectionEnd = 10;

    /// <summary>The value that means no caret and no selection.</summary>
    private const int None = -1;

    /// <summary>Verifies that plain text has no caret and no selection.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Plain_HoldsTheTextWithNothingMarked()
    {
        var text = AccessibleText.Plain(Words);

        using (Assert.Multiple())
        {
            await Assert.That(text.Value).IsEqualTo(Words);
            await Assert.That(text.CaretOffset).IsEqualTo(None);
            await Assert.That(text.SelectionStart).IsEqualTo(None);
            await Assert.That(text.SelectionEnd).IsEqualTo(None);
        }
    }

    /// <summary>Verifies that text built with a caret and a selection keeps each number as given.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task New_KeepsTheCaretAndTheSelection()
    {
        var text = new AccessibleText(Words, Caret, SelectionStart, SelectionEnd);

        using (Assert.Multiple())
        {
            await Assert.That(text.Value).IsEqualTo(Words);
            await Assert.That(text.CaretOffset).IsEqualTo(Caret);
            await Assert.That(text.SelectionStart).IsEqualTo(SelectionStart);
            await Assert.That(text.SelectionEnd).IsEqualTo(SelectionEnd);
        }
    }

    /// <summary>Verifies that two texts with the same value and offsets are equal, and that changing any one of them makes them differ.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Equality_SameValueAndOffsets_IsEqual()
    {
        var text = new AccessibleText(Words, Caret, SelectionStart, SelectionEnd);
        var same = new AccessibleText(Words, Caret, SelectionStart, SelectionEnd);

        using (Assert.Multiple())
        {
            await Assert.That(text).IsEqualTo(same);
            await Assert.That(text.GetHashCode()).IsEqualTo(same.GetHashCode());
            await Assert.That(text).IsNotEqualTo(same with { Value = $"{Words}!" });
            await Assert.That(text).IsNotEqualTo(same with { CaretOffset = Caret + 1 });
            await Assert.That(text).IsNotEqualTo(same with { SelectionStart = SelectionStart + 1 });
            await Assert.That(text).IsNotEqualTo(same with { SelectionEnd = SelectionEnd + 1 });
        }
    }

    /// <summary>Verifies that plain text from any characters at all holds them unchanged with nothing marked.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Plain_AnyText_HoldsItUnchangedWithNothingMarked()
    {
        var checkedCases = 0;
        Gen.String.Sample(
            value =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var text = AccessibleText.Plain(value);
                return text.Value == value
                    && text.CaretOffset == None
                    && text.SelectionStart == None
                    && text.SelectionEnd == None
                    && text == new AccessibleText(value, None, None, None);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that any value and numbers are kept as given, so a bridge reads back what the element wrote.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task New_AnyValueAndOffsets_AreKeptAsGiven()
    {
        var checkedCases = 0;
        Gen.Select(Gen.String, FuzzValues.Int, FuzzValues.Int, FuzzValues.Int).Sample(
            (value, caret, start, end) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var text = new AccessibleText(value, caret, start, end);
                return text.Value == value && text.CaretOffset == caret && text.SelectionStart == start && text.SelectionEnd == end;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }
}
