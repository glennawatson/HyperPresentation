// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Hosting;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Property-based checks for file dialog filter matching, save extension rules and effective filter sets.</summary>
public sealed class FileDialogsFuzzTests
{
    /// <summary>Gets simple alphanumeric stems and extensions.</summary>
    private static Gen<string> Token { get; } = Gen.String[Gen.Char.AlphaNumeric, 1, 8];

    /// <summary>Gets filter patterns: wildcards, extension globs, exact names and empty strings.</summary>
    private static Gen<string> Pattern { get; } = Gen.OneOf(
        Gen.Const("*"),
        Gen.Const("*.*"),
        Gen.Const(string.Empty),
        Token.Select(static ext => $"*.{ext}"),
        Token.Select(static ext => $"*.{ext}*"),
        Token);

    /// <summary>Gets file filters with zero to four patterns.</summary>
    private static Gen<FileFilter> Filter { get; } = Gen.Select(
        Gen.String[0, 12],
        Pattern.Array[0, 4],
        static (name, patterns) => new FileFilter(name, patterns));

    /// <summary>Verifies that <see cref="FileDialogPaths.EffectiveFilters"/> is empty only when given none, and otherwise always includes a catch-all filter.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task EffectiveFilters_AlwaysIncludesCatchAllWhenNonEmpty()
    {
        var cases = 0;
        Gen.Select(Filter.Array[0, 4], Token, Token).Sample(
            (filters, stem, ext) =>
            {
                _ = Interlocked.Increment(ref cases);
                var effective = FileDialogPaths.EffectiveFilters(filters);
                if (filters.Length == 0)
                {
                    return effective.Length == 0;
                }

                var sampleName = $"{stem}.{ext}";
                for (var i = 0; i < effective.Length; i++)
                {
                    if (FileDialogPaths.MatchesFilter(sampleName, effective[i]))
                    {
                        return true;
                    }
                }

                return false;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(cases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that <see cref="FileDialogPaths.ApplySaveExtension"/> is idempotent and preserves existing extensions.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task ApplySaveExtension_IsIdempotentAndPreservesExistingExtensions()
    {
        var cases = 0;
        Gen.Select(Token, Token.Null(), Filter.Null()).Sample(
            (stem, existingExt, filter) =>
            {
                _ = Interlocked.Increment(ref cases);
                var input = existingExt is null ? stem : $"{stem}.{existingExt}";
                var once = FileDialogPaths.ApplySaveExtension(input, filter);
                var twice = FileDialogPaths.ApplySaveExtension(once, filter);
                if (!string.Equals(once, twice, StringComparison.Ordinal))
                {
                    return false;
                }

                return existingExt is null || string.Equals(once, input, StringComparison.Ordinal);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(cases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that an extension glob matches files with that extension regardless of letter case.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task MatchesFilter_IsCaseInsensitiveOnExtensions()
    {
        var cases = 0;
        Gen.Select(Token, Token).Sample(
            (stem, ext) =>
            {
                _ = Interlocked.Increment(ref cases);
                var lower = new FileFilter("Kind", [$"*.{ext.ToLowerInvariant()}"]);
                return FileDialogPaths.MatchesFilter($"{stem}.{ext.ToUpperInvariant()}", lower)
                    && FileDialogPaths.MatchesFilter($"{stem}.{ext.ToLowerInvariant()}", lower);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(cases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }
}
