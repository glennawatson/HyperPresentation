// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Text.Tests;

/// <summary>Checks that a kept run or width is found by its text, style and colour, and by text still in a buffer as by a string.</summary>
public sealed class TextKeyComparerTests
{
    /// <summary>The text size in pixels.</summary>
    private const int Size = 18;

    /// <summary>A word the tests key on.</summary>
    private const string Word = "Hello";

    /// <summary>Another word.</summary>
    private const string Other = "World";

    /// <summary>Opaque black.</summary>
    private const uint Black = 0xFF000000;

    /// <summary>Opaque white.</summary>
    private const uint White = 0xFFFFFFFF;

    /// <summary>Gets the comparer under test.</summary>
    private static TextKeyComparer Comparer => TextKeyComparer.Instance;

    /// <summary>Gets the style the tests key on.</summary>
    private static TextStyle Normal => new(Size, TextWeight.Normal);

    /// <summary>Gets a style of another weight.</summary>
    private static TextStyle Strong => new(Size, TextWeight.Strong);

    /// <summary>Verifies that two run keys are equal only when their text, style and colour all are.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Equals_RunKeys_NeedTextStyleAndColor()
    {
        var key = new TextRunKey(Word, Normal, Black);

        await Assert.That(Comparer.Equals(key, new(Word, Normal, Black))).IsTrue();
        await Assert.That(Comparer.Equals(key, new(Word, Normal, White))).IsFalse();
        await Assert.That(Comparer.Equals(key, new(Word, Strong, Black))).IsFalse();
        await Assert.That(Comparer.Equals(key, new(Other, Normal, Black))).IsFalse();
    }

    /// <summary>Verifies that two width keys are equal only when their text and style both are.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Equals_WidthKeys_NeedTextAndStyle()
    {
        var key = new TextWidthKey(Word, Normal);

        await Assert.That(Comparer.Equals(key, new(Word, Normal))).IsTrue();
        await Assert.That(Comparer.Equals(key, new(Word, Strong))).IsFalse();
        await Assert.That(Comparer.Equals(key, new(Other, Normal))).IsFalse();
    }

    /// <summary>Verifies that a key made of text in a buffer equals the key of the same string, and of nothing else.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Equals_SpanKeys_MatchTheKeyOfTheSameString()
    {
        var run = new TextRunKey(Word, Normal, Black);
        var width = new TextWidthKey(Word, Normal);

        await Assert.That(Comparer.Equals(new TextRunSpanKey(Word.AsSpan(), Normal, Black), run)).IsTrue();
        await Assert.That(Comparer.Equals(new TextRunSpanKey(Word.AsSpan(), Normal, White), run)).IsFalse();
        await Assert.That(Comparer.Equals(new TextRunSpanKey(Word.AsSpan(), Strong, Black), run)).IsFalse();
        await Assert.That(Comparer.Equals(new TextRunSpanKey(Other.AsSpan(), Normal, Black), run)).IsFalse();
        await Assert.That(Comparer.Equals(new TextWidthSpanKey(Word.AsSpan(), Normal), width)).IsTrue();
        await Assert.That(Comparer.Equals(new TextWidthSpanKey(Word.AsSpan(), Strong), width)).IsFalse();
        await Assert.That(Comparer.Equals(new TextWidthSpanKey(Other.AsSpan(), Normal), width)).IsFalse();
    }

    /// <summary>Verifies that a key made of text in a buffer hashes as the key of the same string does, so a lookup by one finds the other.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GetHashCode_SpanKeys_AgreeWithTheKeyOfTheSameString()
    {
        await Assert.That(Comparer.GetHashCode(new TextRunSpanKey(Word.AsSpan(), Normal, Black))).IsEqualTo(Comparer.GetHashCode(new TextRunKey(Word, Normal, Black)));
        await Assert.That(Comparer.GetHashCode(new TextWidthSpanKey(Word.AsSpan(), Normal))).IsEqualTo(Comparer.GetHashCode(new TextWidthKey(Word, Normal)));
        await Assert.That(Comparer.GetHashCode(new TextRunKey(Word, Normal, Black))).IsNotEqualTo(Comparer.GetHashCode(new TextRunKey(Other, Normal, Black)));
    }

    /// <summary>Verifies that the non-generic comparer treats null pair as equal, and compares keys of one kind.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Equals_Objects_CompareKeysOfOneKind()
    {
        System.Collections.IEqualityComparer comparer = Comparer;

        await Assert.That(comparer.Equals(null, null)).IsTrue();
        await Assert.That(comparer.Equals(new TextRunKey(Word, Normal, Black), new TextRunKey(Word, Normal, Black))).IsTrue();
        await Assert.That(comparer.Equals(new TextRunKey(Word, Normal, Black), new TextRunKey(Other, Normal, Black))).IsFalse();
        await Assert.That(comparer.Equals(new TextWidthKey(Word, Normal), new TextWidthKey(Word, Normal))).IsTrue();
        await Assert.That(comparer.Equals(new TextWidthKey(Word, Normal), new TextWidthKey(Word, Strong))).IsFalse();
    }

    /// <summary>Verifies that the non-generic comparer refuses objects that are not keys of the same kind.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Equals_Objects_RefuseMixedKinds()
    {
        System.Collections.IEqualityComparer comparer = Comparer;

        await Assert.That(() => comparer.Equals(new TextRunKey(Word, Normal, Black), new TextWidthKey(Word, Normal))).Throws<ArgumentException>();
        await Assert.That(() => comparer.Equals(new TextWidthKey(Word, Normal), new TextRunKey(Word, Normal, Black))).Throws<ArgumentException>();
        await Assert.That(() => comparer.Equals(null, new TextWidthKey(Word, Normal))).Throws<ArgumentException>();
    }

    /// <summary>Verifies that the non-generic comparer hashes keys as the generic one does, and refuses anything else.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GetHashCode_Objects_HashKeysAndRefuseOthers()
    {
        System.Collections.IEqualityComparer comparer = Comparer;

        await Assert.That(comparer.GetHashCode(new TextRunKey(Word, Normal, Black))).IsEqualTo(Comparer.GetHashCode(new TextRunKey(Word, Normal, Black)));
        await Assert.That(comparer.GetHashCode(new TextWidthKey(Word, Normal))).IsEqualTo(Comparer.GetHashCode(new TextWidthKey(Word, Normal)));
        await Assert.That(() => comparer.GetHashCode(null!)).Throws<ArgumentNullException>();
        await Assert.That(() => comparer.GetHashCode(Word)).Throws<ArgumentException>();
    }

    /// <summary>Verifies that the key made from a span owns the text as a string.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Create_MakesTheKeyOfTheSpan()
    {
        var made = ((IAlternateEqualityComparer<TextRunSpanKey, TextRunKey>)Comparer).Create(new(Word.AsSpan(), Normal, Black));
        var width = ((IAlternateEqualityComparer<TextWidthSpanKey, TextWidthKey>)Comparer).Create(new(Other.AsSpan(), Strong));

        await Assert.That(made).IsEqualTo(new(Word, Normal, Black));
        await Assert.That(width).IsEqualTo(new(Other, Strong));
    }
}
