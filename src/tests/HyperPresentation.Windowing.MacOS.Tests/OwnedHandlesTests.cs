// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Testing;

namespace HyperPresentation.Windowing.Tests;

/// <summary>How the Cocoa window gives back the Core Foundation objects of a frame, once each and never a failed create. It needs no Mac, so it runs everywhere.</summary>
public sealed class OwnedHandlesTests
{
    /// <summary>The most handles a fuzzed run adds, one more than a scope has room for.</summary>
    private const int MostHandles = OwnedHandlesRun.Room + 1;

    /// <summary>The handle a test creates first.</summary>
    private const nint First = 1;

    /// <summary>The handle a test creates second.</summary>
    private const nint Second = 22;

    /// <summary>The handle a test creates third.</summary>
    private const nint Third = 33;

    /// <summary>Verifies that handles are given back newest first.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Dispose_GivesBackNewestFirst()
    {
        var run = OwnedHandlesRun.Of([First, Second, Third]);

        await Assert.That(string.Join(',', run.Released)).IsEqualTo($"{Third},{Second},{First}");
    }

    /// <summary>Verifies that a failed create, which returns 0, is neither held nor given back.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Add_Zero_IsNeitherHeldNorReleased()
    {
        var run = OwnedHandlesRun.Of([0, 0]);

        using (Assert.Multiple())
        {
            await Assert.That(run.CountBeforeDispose).IsEqualTo(0);
            await Assert.That(run.Released).IsEmpty();
        }
    }

    /// <summary>Verifies that disposing twice gives each handle back once.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Dispose_Twice_GivesBackOnce()
    {
        var run = OwnedHandlesRun.Of([First]);

        await Assert.That(run.Released.Count).IsEqualTo(1);
    }

    /// <summary>Verifies that a handle past the room is given back at once and refused.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Add_PastTheRoom_ReleasesTheOverflowFirstAndRefuses()
    {
        var run = OwnedHandlesRun.Of([First, Second, Third, Third + First, Third + Second]);

        using (Assert.Multiple())
        {
            await Assert.That(run.Refused).IsTrue();
            await Assert.That(run.CountBeforeDispose).IsEqualTo(OwnedHandlesRun.Room);
            await Assert.That(run.Released[0]).IsEqualTo(Third + Second);
            await Assert.That(run.Released[^1]).IsEqualTo(First);
        }
    }

    /// <summary>Verifies that for any run of creates, some failed, each handle made is given back exactly once and a scope gives back newest first.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyCreates_AreGivenBackOnceNewestFirst()
    {
        var checkedCases = 0;
        Gen.Int[0, 1].List[0, MostHandles].Sample(
            picks =>
            {
                _ = Interlocked.Increment(ref checkedCases);

                // A pick of 0 is a failed create; any other pick is a handle that is unique in the run.
                List<nint> handles = [.. picks.Select(static (pick, index) => pick == 0 ? 0 : (nint)(index + 1))];
                var run = OwnedHandlesRun.Of(handles);
                var held = run.Made.Take(OwnedHandlesRun.Room).Reverse();
                var overflow = run.Made.Skip(OwnedHandlesRun.Room);

                // An overflowing handle is given back at once, so it comes before the rest, which come newest first.
                return run.Released.SequenceEqual(overflow.Concat(held)) && run.Refused == overflow.Any();
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }
}
