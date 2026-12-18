// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Testing;
using HyperPresentation.Text.Shaping;

namespace HyperPresentation.Text.Tests;

/// <summary>Gives glyph positions any advance, offsets and attachment.</summary>
public sealed class GlyphPositionFuzzTests
{
    /// <summary>Verifies a new position keeps its three numbers and attaches to nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyNumbers_AreKeptAndNothingIsAttached()
    {
        var cases = new CaseCount();
        Gen.Select(FuzzNumbers.Number, FuzzNumbers.Number, FuzzNumbers.Number).Sample(
            (advance, offsetX, offsetY) =>
            {
                _ = cases.Add();
                var position = new GlyphPosition(advance, offsetX, offsetY);
                var (deconstructedAdvance, deconstructedX, deconstructedY) = position;
                return position.XAdvance == advance && position.XOffset == offsetX && position.YOffset == offsetY
                    && deconstructedAdvance == advance && deconstructedX == offsetX && deconstructedY == offsetY
                    && position.AttachTo == -1 && position.Attach == AttachKind.None && position.AttachX == 0 && position.AttachY == 0;
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Verifies every attachment setting is kept, is part of the position's equality, and is not shared with a copy.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyAttachment_IsKeptAndComparedByValue()
    {
        var cases = new CaseCount();
        Gen.Select(FuzzNumbers.Number, Gen.Enum<AttachKind>(), FuzzNumbers.Number, FuzzNumbers.Number).Sample(
            (target, kind, across, up) =>
            {
                _ = cases.Add();
                var plain = new GlyphPosition(0, 0, 0);
                var attached = plain;
                attached.AttachTo = target;
                attached.Attach = kind;
                attached.AttachX = across;
                attached.AttachY = up;
                var copy = attached;
                copy.AttachX = across + 1;
                return attached.AttachTo == target && attached.Attach == kind && attached.AttachX == across && attached.AttachY == up
                    && plain.AttachTo == -1 && copy != attached && (attached == plain) == (target == -1 && kind == AttachKind.None && across == 0 && up == 0);
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Verifies the equality of positions follows the rules of equality.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyPositions_FollowTheRulesOfEquality()
    {
        Gen.Select(FuzzNumbers.Number, FuzzNumbers.Number, FuzzNumbers.Number, static (advance, offsetX, offsetY) => new GlyphPosition(advance, offsetX, offsetY)).Equality();

        await Assert.That(new GlyphPosition(0, 0, 0)).IsEqualTo(new(0, 0, 0));
    }
}
