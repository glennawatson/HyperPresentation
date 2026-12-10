// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace AllocationHarness;

/// <summary>
/// Runs the benchmarks for allocation tracing without BenchmarkDotNet's process and build for each benchmark: the
/// generated <see cref="GeneratedCases"/> list calls every benchmark directly, in this one process. Allocations are
/// deterministic, so each benchmark gets one launch, one warm-up call and one measured window.
/// </summary>
internal static class Harness
{
    /// <summary>The marker for the filter argument.</summary>
    private const string FilterOption = "--filter";

    /// <summary>Runs the benchmarks whose names match the filters in the arguments.</summary>
    /// <param name="args">The arguments: <c>--alloc</c>, and <c>--filter</c> followed by globs.</param>
    /// <param name="output">Where progress and failures are written.</param>
    /// <returns>0 when every benchmark ran, 1 when one failed or none matched.</returns>
    internal static async Task<int> RunAsync(string[] args, TextWriter output)
    {
        var filterAt = Array.IndexOf(args, FilterOption);
        var filters = filterAt < 0 ? [] : args[(filterAt + 1)..].Where(static a => !a.StartsWith("--", StringComparison.Ordinal)).ToArray();
        var all = new List<CaseEntry>();
        GeneratedCases.Add(all);
        var cases = all.Where(entry => filters.Length == 0 || Array.Exists(filters, filter => Matches(filter, entry.FilterName))).ToList();
        await output.WriteLineAsync($"Allocation harness: {cases.Count} benchmark(s).");
        var failed = 0;
        foreach (var entry in cases)
        {
            try
            {
                await entry.Run();
            }
            catch (Exception exception)
            {
                failed++;
                await output.WriteLineAsync($"FAILED {entry.Name}: {exception.GetType().Name}: {exception.Message}");
            }
        }

        await output.WriteLineAsync($"Allocation harness finished: {cases.Count - failed} ran, {failed} failed.");
        return cases.Count == 0 || failed != 0 ? 1 : 0;
    }

    /// <summary>
    /// Tells whether a name matches a glob, ignoring case: <c>*</c> stands for any run of characters and <c>?</c> for any one. It walks
    /// both strings once, going back only to the last <c>*</c>, so no glob can make it slow.
    /// </summary>
    /// <param name="glob">The glob.</param>
    /// <param name="name">The benchmark's name.</param>
    /// <returns><see langword="true"/> when the name matches.</returns>
    internal static bool Matches(string glob, string name)
    {
        var g = 0;
        var n = 0;
        var star = -1;
        var resume = 0;
        while (n < name.Length)
        {
            if (g < glob.Length && glob[g] == '*')
            {
                star = g;
                resume = n;
                g++;
            }
            else if (g < glob.Length && (glob[g] == '?' || char.ToUpperInvariant(glob[g]) == char.ToUpperInvariant(name[n])))
            {
                g++;
                n++;
            }
            else if (star >= 0)
            {
                // The last star takes one more character and the rest of the glob tries again from there.
                resume++;
                g = star + 1;
                n = resume;
            }
            else
            {
                return false;
            }
        }

        while (g < glob.Length && glob[g] == '*')
        {
            g++;
        }

        return g == glob.Length;
    }
}
