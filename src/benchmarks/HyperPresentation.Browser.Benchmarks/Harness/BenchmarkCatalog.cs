// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Benchmarks.Harness;

/// <summary>
/// Lists the benchmarks of this program. The build writes the list from the methods marked as benchmarks, so finding one and
/// calling it needs no reflection, which a page pays for in download size and in time.
/// </summary>
public static partial class BenchmarkCatalog
{
    /// <summary>Finds the benchmarks whose name or whose values hold some text.</summary>
    /// <param name="filter">The text, or nothing for every benchmark.</param>
    /// <returns>The benchmarks, once for each choice of the values their class takes.</returns>
    public static List<BenchmarkCase> Find(string filter)
    {
        var all = new List<BenchmarkCase>();
        AddAll(all);
        if (filter.Length == 0)
        {
            return all;
        }

        var found = new List<BenchmarkCase>();
        foreach (var benchmark in all)
        {
            // A choice of values can be asked for too, as one back end of several.
            if (benchmark.Name.Contains(filter, StringComparison.OrdinalIgnoreCase) || benchmark.Parameters.Contains(filter, StringComparison.OrdinalIgnoreCase))
            {
                found.Add(benchmark);
            }
        }

        return found;
    }

    /// <summary>Adds every benchmark of this program. The build writes the body.</summary>
    /// <param name="cases">The list, which is added to.</param>
    static partial void AddAll(List<BenchmarkCase> cases);
}
