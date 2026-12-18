// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Rendering.Metal.ObjectiveC;
using HyperPresentation.Testing;

namespace HyperPresentation.Windowing.Tests;

/// <summary>
/// How an Objective-C reference owns one hold on its object: an adopted hold and a hold it took itself are each given back once,
/// and nothing is held for no object. The holds go to a counting stand-in for the runtime, so these run without a Mac.
/// </summary>
public sealed class ObjectiveCReferenceTests
{
    /// <summary>An address that stands for an object.</summary>
    private const nint Address = 0x1000;

    /// <summary>The most references one generated run makes.</summary>
    private const int MostReferences = 16;

    /// <summary>Verifies that an adopted reference takes no hold, gives back the one it was given once, and shows no object once closed.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Adopt_GivesBackTheHoldItWasGivenOnce()
    {
        var holds = new CountingObjectiveCHolds();
        var reference = ObjectiveCReference.Adopt(holds, Address)!;
        var open = reference.Object;
        Disposal.Twice(reference);

        using (Assert.Multiple())
        {
            await Assert.That(open.ToPointer()).IsEqualTo(Address);
            await Assert.That(holds.Retains).IsEqualTo(0);
            await Assert.That(holds.Releases).IsEqualTo(1);
            await Assert.That(holds.BalanceOf(Address)).IsEqualTo(-1);
            await Assert.That(reference.Object.IsNone).IsTrue();
            await Assert.That(ObjectiveCReference.ObjectOf(reference).IsNone).IsTrue();
        }
    }

    /// <summary>Verifies that a kept reference takes its own hold and gives it back, leaving the object as it found it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Keep_TakesAndGivesBackItsOwnHold()
    {
        var holds = new CountingObjectiveCHolds();
        var reference = ObjectiveCReference.Keep(holds, Address)!;
        var held = holds.BalanceOf(Address);
        var open = ObjectiveCReference.ObjectOf(reference);
        reference.Dispose();

        using (Assert.Multiple())
        {
            await Assert.That(held).IsEqualTo(1);
            await Assert.That(open.ToPointer()).IsEqualTo(Address);
            await Assert.That(holds.BalanceOf(Address)).IsEqualTo(0);
        }
    }

    /// <summary>Verifies that no object makes no reference and takes no hold, and that a missing runtime is refused.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task NoObject_MakesNoReference()
    {
        var holds = new CountingObjectiveCHolds();

        using (Assert.Multiple())
        {
            await Assert.That(ObjectiveCReference.Adopt(holds, 0)).IsNull();
            await Assert.That(ObjectiveCReference.Keep(holds, 0)).IsNull();
            await Assert.That(ObjectiveCReference.ObjectOf(null)).IsEqualTo(ObjectiveCObject.None);
            await Assert.That(holds.Retains + holds.Releases).IsEqualTo(0);
            await Assert.That(static () => ObjectiveCReference.Adopt(null!, Address)).Throws<ArgumentNullException>();
            await Assert.That(static () => ObjectiveCReference.Keep(null!, Address)).Throws<ArgumentNullException>();
        }
    }

    /// <summary>
    /// Verifies that for any mix of adopted and kept references to a few objects, disposed in any order, each reference gives back
    /// exactly one hold, so every object ends with only its adopted holds given back.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyReferences_GiveBackOneHoldEach()
    {
        var checkedCases = 0;
        Gen.Select(Gen.Int[1, 4], Gen.Bool, static (address, adopt) => new ReferencePick(address, adopt)).List[0, MostReferences].Sample(
            picks =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var holds = new CountingObjectiveCHolds();
                var made = picks.ConvertAll(pick => pick.Adopt ? ObjectiveCReference.Adopt(holds, pick.Address)! : ObjectiveCReference.Keep(holds, pick.Address)!);

                // Disposing from the end checks the order does not matter, as a finalizer may close them in any order.
                for (var i = made.Count - 1; i >= 0; i--)
                {
                    made[i].Dispose();
                }

                return holds.Releases == picks.Count
                    && picks.TrueForAll(pick => holds.BalanceOf(pick.Address) == -picks.Count(other => other.Address == pick.Address && other.Adopt));
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>One reference a generated run makes.</summary>
    /// <param name="Address">The object's address, from 1 up.</param>
    /// <param name="Adopt">Whether the reference adopts a hold rather than taking its own.</param>
    private sealed record ReferencePick(int Address, bool Adopt);
}
