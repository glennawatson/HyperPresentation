// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Sheets;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks the memory pressure questions the neighbour preparer asks before it works ahead.</summary>
public sealed class MemoryPressureTests
{
    /// <summary>The bytes of the cache budget.</summary>
    private const long Budget = 1000;

    /// <summary>The bytes of a tile that leaves the cache under nine tenths full.</summary>
    private const long Small = 800;

    /// <summary>The bytes of a tile that fills nine tenths of the cache.</summary>
    private const long Large = 900;

    /// <summary>Verifies that the cache counts as full from nine tenths of its budget.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task IsCacheFull_ComesAtNineTenthsOfTheBudget()
    {
        using var cache = new TileCache(Budget);
        var empty = MemoryPressure.IsCacheFull(cache);
        cache.Add(new(1, 0, 0, 0, 0, 0), new FakeSurface(Small));
        var under = MemoryPressure.IsCacheFull(cache);
        cache.Add(new(1, 0, 0, 0, 1, 0), new FakeSurface(Large - Small));

        await Assert.That(empty).IsFalse();
        await Assert.That(under).IsFalse();
        await Assert.That(MemoryPressure.IsCacheFull(cache)).IsTrue();
    }

    /// <summary>Verifies that a missing cache is refused.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task IsCacheFull_RefusesNoCache() =>
        await Assert.That(static () => MemoryPressure.IsCacheFull(null!)).Throws<ArgumentNullException>();

    /// <summary>Verifies that the system pressure question answers from the runtime's memory load and thresholds.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task IsSystemHigh_ReadsTheRuntimesMemoryLoad()
    {
        var info = GC.GetGCMemoryInfo();
        var high = MemoryPressure.IsSystemHigh();

        // The load may move between the two reads, so only the answer that cannot change is checked: no threshold means no pressure.
        await Assert.That(info.HighMemoryLoadThresholdBytes > 0 || !high).IsTrue();
    }

    /// <summary>Verifies that a load at or past the high level is high, and that with no high level reported nothing is.</summary>
    /// <param name="load">The memory load.</param>
    /// <param name="high">The high level, or zero for none.</param>
    /// <param name="expected">Whether the load is high.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(Large, Large, true)]
    [Arguments(Small, Large, false)]
    [Arguments(Large, 0L, false)]
    public async Task IsHigh_ComparesTheLoadWithTheHighLevel(long load, long high, bool expected) =>
        await Assert.That(MemoryPressure.IsHigh(load, high)).IsEqualTo(expected);

    /// <summary>Verifies that memory is short when the cache is full without asking the system, and otherwise when the system is short.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task IsShort_AsksTheSystemOnlyWhenTheCacheHasRoom()
    {
        using var cache = new TileCache(Budget);
        var asked = 0;
        bool Short()
        {
            asked++;
            return true;
        }

        var roomShort = MemoryPressure.IsShort(cache, Short);
        var roomFine = MemoryPressure.IsShort(cache, static () => false);
        cache.Add(new(1, 0, 0, 0, 0, 0), new FakeSurface(Large));
        var full = MemoryPressure.IsShort(cache, Short);

        await Assert.That(roomShort).IsTrue();
        await Assert.That(roomFine).IsFalse();
        await Assert.That(full).IsTrue();
        await Assert.That(asked).IsEqualTo(1);
    }
}
