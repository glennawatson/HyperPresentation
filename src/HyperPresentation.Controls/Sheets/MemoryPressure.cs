// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Sheets;

/// <summary>Tells whether memory is short enough that optional work should wait.</summary>
public static class MemoryPressure
{
    /// <summary>The share of the tile budget, as a percentage, above which the tile cache counts as full.</summary>
    private const int FullPercent = 90;

    /// <summary>The percentage scale.</summary>
    private const int Hundred = 100;

    /// <summary>Gets whether the system's memory load is at or above the level the runtime calls high.</summary>
    /// <returns><see langword="true"/> when the system is short of memory.</returns>
    public static bool IsSystemHigh()
    {
        var info = GC.GetGCMemoryInfo();
        return IsHigh(info.MemoryLoadBytes, info.HighMemoryLoadThresholdBytes);
    }

    /// <summary>Gets whether the tile cache is close to its budget.</summary>
    /// <param name="cache">The cache.</param>
    /// <returns><see langword="true"/> when the cache holds nine tenths of its budget or more.</returns>
    public static bool IsCacheFull(TileCache cache)
    {
        ArgumentNullException.ThrowIfNull(cache);
        return cache.CurrentBytes * Hundred >= cache.BudgetBytes * FullPercent;
    }

    /// <summary>Gets whether a memory load is at or above the high level; a runtime that reports no high level is never high.</summary>
    /// <param name="load">The memory load, in bytes.</param>
    /// <param name="high">The level the runtime calls high, in bytes, or zero when it reports none.</param>
    /// <returns><see langword="true"/> when the load is high.</returns>
    internal static bool IsHigh(long load, long high) => high > 0 && load >= high;

    /// <summary>Gets whether memory is short for optional work: the tile cache is close to its budget, or else the system is short.</summary>
    /// <param name="cache">The cache.</param>
    /// <param name="systemHigh">Reads the system's memory load, asked only when the cache has room.</param>
    /// <returns><see langword="true"/> when memory is short.</returns>
    internal static bool IsShort(TileCache cache, Func<bool> systemHigh) => IsCacheFull(cache) || systemHigh();
}
