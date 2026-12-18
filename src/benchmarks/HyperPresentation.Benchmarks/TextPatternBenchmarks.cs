// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using BenchmarkDotNet.Attributes;
using HyperPresentation.Core.Patterns;

namespace HyperPresentation.Benchmarks;

/// <summary>
/// Measures compiling a pattern and matching whole values by each of the matcher's ways: a choice of words, a state table with
/// and without a vector scan, word boundaries, characters beyond the listed ones, a first use over the pattern's places,
/// a pattern of many states, and following the instructions.
/// </summary>
public class TextPatternBenchmarks
{
    /// <summary>The length of the long values.</summary>
    private const int Long = 1000;

    /// <summary>An odd number whose products scatter.</summary>
    private const uint Scatter = 0x9E37_79B9;

    /// <summary>The place of the top bit of a product.</summary>
    private const int TopBit = 31;

    /// <summary>A long run of one word.</summary>
    private readonly string _word = new('a', Long);

    /// <summary>A long run of one word of characters past those a table lists.</summary>
    private readonly string _cyrillic = new('\u0416', Long);

    /// <summary>Two letters in no order, which lead a pattern of many states from one to another.</summary>
    private readonly string _letters = string.Create(Long, 0, static (span, _) =>
    {
        // The top bit of each product by an odd number falls in no short order.
        for (var i = 0; i < span.Length; i++)
        {
            span[i] = (unchecked((uint)(i + 1) * Scatter) >> TopBit) == 0 ? 'a' : 'b';
        }
    });

    /// <summary>A pattern of plain characters.</summary>
    private TextPattern _literal = null!;

    /// <summary>A pattern matched by its table.</summary>
    private TextPattern _code = null!;

    /// <summary>A pattern whose table skips runs.</summary>
    private TextPattern _words = null!;

    /// <summary>A pattern that asks about word boundaries.</summary>
    private TextPattern _boundaries = null!;

    /// <summary>A pattern of many states, whose table holds those the values reach.</summary>
    private TextPattern _large = null!;

    /// <summary>A pattern with more places than a mask has bits, so matched by following its instructions.</summary>
    private TextPattern _followed = null!;

    /// <summary>Compiles the patterns.</summary>
    [GlobalSetup]
    public void Setup()
    {
        _literal = PatternCompiler.Compile("red|green|blue", CancellationToken.None);
        _large = PatternCompiler.Compile("(a|b)*a(a|b){9}", CancellationToken.None);
        _followed = PatternCompiler.Compile("(?:a|b){0,70}c", CancellationToken.None);
        _code = PatternCompiler.Compile("[A-Z]{2}-\\d{2,4}", CancellationToken.None);
        _words = PatternCompiler.Compile("\\w+", CancellationToken.None);
        _boundaries = PatternCompiler.Compile("\\b\\w+\\b( \\b\\w+\\b)*", CancellationToken.None);
    }

    /// <summary>Compiles a pattern.</summary>
    /// <returns>The pattern.</returns>
    [Benchmark]
    public TextPattern Compile() => PatternCompiler.Compile("\\w+@\\w+\\.com", CancellationToken.None);

    /// <summary>Compiles a pattern and matches it once.</summary>
    /// <returns>The outcome.</returns>
    [Benchmark]
    public PatternOutcome FirstUse() => PatternMatcher.Match(Compile(), "someone@example.com", CancellationToken.None).Outcome;

    /// <summary>Matches a long value by a pattern of many states.</summary>
    /// <returns>The outcome.</returns>
    [Benchmark]
    public PatternOutcome Large() => PatternMatcher.Match(_large, _letters, CancellationToken.None).Outcome;

    /// <summary>Matches one of a choice of words.</summary>
    /// <returns>The outcome.</returns>
    [Benchmark]
    public PatternOutcome Literal() => PatternMatcher.Match(_literal, "green", CancellationToken.None).Outcome;

    /// <summary>Matches a short value by the table.</summary>
    /// <returns>The outcome.</returns>
    [Benchmark]
    public PatternOutcome Table() => PatternMatcher.Match(_code, "AB-1234", CancellationToken.None).Outcome;

    /// <summary>Matches a long run by the table and its scan.</summary>
    /// <returns>The outcome.</returns>
    [Benchmark]
    public PatternOutcome Run() => PatternMatcher.Match(_words, _word, CancellationToken.None).Outcome;

    /// <summary>Matches a value of characters the table sorts as it meets them.</summary>
    /// <returns>The outcome.</returns>
    [Benchmark]
    public PatternOutcome Foreign() => PatternMatcher.Match(_words, _cyrillic, CancellationToken.None).Outcome;

    /// <summary>Matches a sentence against a pattern with word boundaries.</summary>
    /// <returns>The outcome.</returns>
    [Benchmark]
    public PatternOutcome Boundaries() => PatternMatcher.Match(_boundaries, "the quick brown fox jumps over the lazy dog", CancellationToken.None).Outcome;

    /// <summary>Matches by following the instructions.</summary>
    /// <returns>The outcome.</returns>
    [Benchmark]
    public PatternOutcome Followed() => PatternMatcher.Match(_followed, "abababababababababababc", CancellationToken.None).Outcome;
}
