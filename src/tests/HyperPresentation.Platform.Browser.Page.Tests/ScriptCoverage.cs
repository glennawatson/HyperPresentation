// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using System.Text;

namespace HyperPresentation.Platform.Browser.Page.Tests;

/// <summary>
/// Turns what a browser says it ran of a script into the lines that ran, and writes them as an LCOV report, which is what the code
/// analysis reads for JavaScript. The .NET coverage collector cannot see the page's JavaScript, so the browser is asked.
/// </summary>
internal static class ScriptCoverage
{
    /// <summary>What a line that is only a comment starts with.</summary>
    private const string Comment = "//";

    /// <summary>Finds each line of a script that holds code, and how often the browser ran it.</summary>
    /// <param name="source">The script.</param>
    /// <param name="ranges">The parts of the script the browser counted. A part inside another is the more exact of the two.</param>
    /// <returns>The lines with code, the first numbered 1.</returns>
    internal static List<LineHits> LinesOf(string source, IEnumerable<CoveredRange> ranges)
    {
        // Each character takes the count of the smallest part it is in, so the parts are laid down from the outermost in.
        var counts = new int[source.Length];
        foreach (var range in ranges.OrderBy(static range => range.Start).ThenByDescending(static range => range.End))
        {
            var start = Math.Clamp(range.Start, 0, source.Length);
            var end = Math.Clamp(range.End, start, source.Length);
            Array.Fill(counts, range.Count, start, end - start);
        }

        var lines = new List<LineHits>();
        var number = 1;
        var at = 0;
        while (at < source.Length)
        {
            var end = source.IndexOf('\n', at);
            end = end < 0 ? source.Length : end;
            var text = source.AsSpan(at, end - at).Trim();
            if (!text.IsEmpty && !text.StartsWith(Comment, StringComparison.Ordinal))
            {
                lines.Add(new(number, HitsOf(source, counts, at, end)));
            }

            at = end + 1;
            number++;
        }

        return lines;
    }

    /// <summary>Writes one script's lines as an LCOV record.</summary>
    /// <param name="path">The script's path.</param>
    /// <param name="lines">The lines with code.</param>
    /// <returns>The record.</returns>
    internal static string Lcov(string path, IEnumerable<LineHits> lines)
    {
        var text = new StringBuilder().Append("SF:").Append(path).Append('\n');
        foreach (var line in lines)
        {
            _ = text.Append(CultureInfo.InvariantCulture, $"DA:{line.Line},{line.Hits}\n");
        }

        return text.Append("end_of_record\n").ToString();
    }

    /// <summary>Finds how often a line ran: the most any of its code did, so a line that ran in part counts as run.</summary>
    /// <param name="source">The script.</param>
    /// <param name="counts">How often each character ran.</param>
    /// <param name="start">Where the line starts.</param>
    /// <param name="end">Where the line ends.</param>
    /// <returns>The count.</returns>
    private static int HitsOf(string source, int[] counts, int start, int end)
    {
        var hits = 0;
        for (var at = start; at < end; at++)
        {
            if (!char.IsWhiteSpace(source[at]))
            {
                hits = Math.Max(hits, counts[at]);
            }
        }

        return hits;
    }
}
