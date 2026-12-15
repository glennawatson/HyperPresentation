// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Core.Input;
using HyperPresentation.Testing;

namespace HyperPresentation.Core.Tests;

/// <summary>Checks that modifier keys are read from state bits as each window system's masks say.</summary>
public sealed class ModifierMasksFuzzTests
{
    /// <summary>The number of bits in a state word.</summary>
    private const int StateBits = 64;

    /// <summary>Gets one mask: usually a single bit, as window systems use, sometimes none or several.</summary>
    private static Gen<ulong> Mask { get; } = Gen.Frequency(
        (FuzzCounts.Common, Gen.Int[0, StateBits - 1].Select(static bit => 1UL << bit)),
        (FuzzCounts.Rare, Gen.OneOf(Gen.Const(0UL), Gen.ULong)));

    /// <summary>Gets four masks, sometimes sharing a bit, as a window system that reports one key two ways would.</summary>
    private static Gen<ModifierMasks> Masks { get; } = Gen.Select(Mask, Mask, Mask, Mask, Gen.Bool, static (shift, control, alt, meta, shared) =>
        new ModifierMasks(shift, control, shared ? shift : alt, meta));

    /// <summary>Gets state bits: often made of the masks themselves, so each modifier is held as often as not.</summary>
    private static Gen<(ModifierMasks Masks, ulong State)> Cases { get; } = Masks.SelectMany(static masks => Gen.Frequency(
        (FuzzCounts.Common, Gen.Select(Gen.Bool, Gen.Bool, Gen.Bool, Gen.Bool, (s, c, a, m) =>
            (s ? masks.Shift : 0) | (c ? masks.Control : 0) | (a ? masks.Alt : 0) | (m ? masks.Meta : 0))),
        (FuzzCounts.Rare, Gen.ULong)).Select(state => (masks, state)));

    /// <summary>Verifies that each modifier is held exactly when its mask shares a bit with the state, checked one modifier at a time.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Read_MatchesEachMaskOnItsOwn()
    {
        var checkedCases = 0;
        Cases.Sample(
            (masks, state) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var expected = KeyModifiers.None;
                expected |= (state & masks.Shift) != 0 ? KeyModifiers.Shift : KeyModifiers.None;
                expected |= (state & masks.Control) != 0 ? KeyModifiers.Control : KeyModifiers.None;
                expected |= (state & masks.Alt) != 0 ? KeyModifiers.Alt : KeyModifiers.None;
                expected |= (state & masks.Meta) != 0 ? KeyModifiers.Meta : KeyModifiers.None;
                return masks.Read(state) == expected;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that no modifier is held when no state bit is set, and every one is held when all are.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Read_NoBitsIsNoneAndEveryBitIsEveryMaskedKey()
    {
        var masks = new ModifierMasks(1, 1 << 2, 1 << 3, 1 << 6);

        using (Assert.Multiple())
        {
            await Assert.That(masks.Read(0)).IsEqualTo(KeyModifiers.None);
            await Assert.That(masks.Read(ulong.MaxValue)).IsEqualTo(KeyModifiers.Shift | KeyModifiers.Control | KeyModifiers.Alt | KeyModifiers.Meta);
        }
    }
}
