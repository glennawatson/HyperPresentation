// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Sheets;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks tile keys: equality on every part, matching hash codes, and previews.</summary>
public sealed class TileKeyTests
{
    /// <summary>A document.</summary>
    private const int Document = 1;

    /// <summary>A sheet.</summary>
    private const int Sheet = 2;

    /// <summary>A scale key.</summary>
    private const int Scale = 3;

    /// <summary>A tone id.</summary>
    private const int Tone = 4;

    /// <summary>A column.</summary>
    private const short Column = 5;

    /// <summary>A row.</summary>
    private const short Row = 6;

    /// <summary>Verifies that a key equals one made of the same parts and differs when any part differs.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Equality_ComparesEveryPart()
    {
        var key = new TileKey(Document, Sheet, Scale, Tone, Column, Row);

        await Assert.That(key.Equals(key with { })).IsTrue();
        await Assert.That(key.Equals(key with { SourceId = Document + 1 })).IsFalse();
        await Assert.That(key.Equals(key with { Sheet = Sheet + 1 })).IsFalse();
        await Assert.That(key.Equals(key with { ScaleKey = Scale + 1 })).IsFalse();
        await Assert.That(key.Equals(key with { ToneId = Tone + 1 })).IsFalse();
        await Assert.That(key.Equals(key with { Column = Column + 1 })).IsFalse();
        await Assert.That(key.Equals(key with { Row = Row + 1 })).IsFalse();
    }

    /// <summary>Verifies that equal keys hash alike and keys that differ in a part mostly hash apart.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GetHashCode_FollowsEquality()
    {
        var key = new TileKey(Document, Sheet, Scale, Tone, Column, Row);

        await Assert.That(key.GetHashCode()).IsEqualTo(new TileKey(Document, Sheet, Scale, Tone, Column, Row).GetHashCode());
        await Assert.That(key.GetHashCode()).IsNotEqualTo((key with { SourceId = Document + 1 }).GetHashCode());
        await Assert.That(key.GetHashCode()).IsNotEqualTo((key with { Row = Row + 1 }).GetHashCode());
    }

    /// <summary>Verifies that a preview key is marked by its negative column, and a tile key is not.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Preview_IsMarkedByItsColumn()
    {
        var preview = TileKey.Preview(Document, Sheet, Tone);

        await Assert.That(preview.IsPreview).IsTrue();
        await Assert.That(preview.Column).IsEqualTo((short)-1);
        await Assert.That(new TileKey(Document, Sheet, Scale, Tone, 0, 0).IsPreview).IsFalse();
    }
}
