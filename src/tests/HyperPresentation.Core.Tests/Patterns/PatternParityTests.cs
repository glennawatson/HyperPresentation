// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Text.RegularExpressions;
using CsCheck;
using HyperPresentation.Core.Patterns;
using HyperPresentation.Testing;

namespace HyperPresentation.Core.Tests.Patterns;

/// <summary>
/// Checks the matcher against the framework's regular expressions, each written here as a constant, over values made of the
/// characters they treat specially. A match counts when it covers the whole value, as the attribute requires.
/// </summary>
public sealed class PatternParityTests
{
    /// <summary>The longest value made.</summary>
    private const int Longest = 14;

    /// <summary>The time the framework's matcher is given.</summary>
    private const int Milliseconds = 2000;

    /// <summary>Gets the framework's matchers, whose own patterns the matcher under test compiles.</summary>
    private static Regex[] Framework { get; } =
    [
        Made(new("abc", RegexOptions.None, TimeSpan.FromMilliseconds(Milliseconds))),
        Made(new("(a|[b-c]|\\d)*x(?:[^a]|b)(\\w|-)", RegexOptions.None, TimeSpan.FromMilliseconds(Milliseconds))),
        Made(new("a|ab", RegexOptions.None, TimeSpan.FromMilliseconds(Milliseconds))),
        Made(new("ab|a", RegexOptions.None, TimeSpan.FromMilliseconds(Milliseconds))),
        Made(new("a*?", RegexOptions.None, TimeSpan.FromMilliseconds(Milliseconds))),
        Made(new("a*?b", RegexOptions.None, TimeSpan.FromMilliseconds(Milliseconds))),
        Made(new("a+?a", RegexOptions.None, TimeSpan.FromMilliseconds(Milliseconds))),
        Made(new("a??b?", RegexOptions.None, TimeSpan.FromMilliseconds(Milliseconds))),
        Made(new("(?:a?){3}(?:b|){2}a{2}", RegexOptions.None, TimeSpan.FromMilliseconds(Milliseconds))),
        Made(new("[\\a\\e\\f\\r\\v]+\\a?\\e?\\f?\\r?\\v?", RegexOptions.None, TimeSpan.FromMilliseconds(Milliseconds))),
        Made(new("(a|b)*a(a|b){9}", RegexOptions.None, TimeSpan.FromMilliseconds(Milliseconds))),
        Made(new("b{0,300}a", RegexOptions.None, TimeSpan.FromMilliseconds(Milliseconds))),
        Made(new("red|re|green|gr|blue|a(?:b|c)x?", RegexOptions.None, TimeSpan.FromMilliseconds(Milliseconds))),
        Made(new("ab(?:c|d)*ab", RegexOptions.None, TimeSpan.FromMilliseconds(Milliseconds))),
        Made(new("x(?:ab)?b$", RegexOptions.None, TimeSpan.FromMilliseconds(Milliseconds))),
        Made(new("a|b|c|d|e|f|g|h|i|j|k|l|m|n|o|p|q", RegexOptions.None, TimeSpan.FromMilliseconds(Milliseconds))),
        Made(new("\\b\\w+\\b( \\b\\w+\\b)*", RegexOptions.None, TimeSpan.FromMilliseconds(Milliseconds))),
        Made(new("(?:\\ba|b)\\b.|\\b-\\ba", RegexOptions.None, TimeSpan.FromMilliseconds(Milliseconds))),
        Made(new("^\\b[^a]\\b$", RegexOptions.None, TimeSpan.FromMilliseconds(Milliseconds))),
        Made(new("\\u0100+\\u0416?.", RegexOptions.None, TimeSpan.FromMilliseconds(Milliseconds))),
        Made(new("[^\\u0416]+\\d*", RegexOptions.None, TimeSpan.FromMilliseconds(Milliseconds))),
        Made(new("(a|ab)(b|)", RegexOptions.None, TimeSpan.FromMilliseconds(Milliseconds))),
        Made(new("^(?:a+)+$", RegexOptions.None, TimeSpan.FromMilliseconds(Milliseconds))),
        Made(new("(ab|a)*b", RegexOptions.None, TimeSpan.FromMilliseconds(Milliseconds))),
        Made(new("(a+|b)*c", RegexOptions.None, TimeSpan.FromMilliseconds(Milliseconds))),
        Made(new("a{2,4}", RegexOptions.None, TimeSpan.FromMilliseconds(Milliseconds))),
        Made(new("a{2,}?b", RegexOptions.None, TimeSpan.FromMilliseconds(Milliseconds))),
        Made(new("(?:ab){2}", RegexOptions.None, TimeSpan.FromMilliseconds(Milliseconds))),
        Made(new("a{,2}", RegexOptions.None, TimeSpan.FromMilliseconds(Milliseconds))),
        Made(new("a{b}{2x}{", RegexOptions.None, TimeSpan.FromMilliseconds(Milliseconds))),
        Made(new("[A-Z]{2}-\\d{2,4}", RegexOptions.None, TimeSpan.FromMilliseconds(Milliseconds))),
        Made(new("[a-c_]+[^a-c]*", RegexOptions.None, TimeSpan.FromMilliseconds(Milliseconds))),
        Made(new("[]a]+[^]a]", RegexOptions.None, TimeSpan.FromMilliseconds(Milliseconds))),
        Made(new("[-a][a-][\\b\\-\\]]", RegexOptions.None, TimeSpan.FromMilliseconds(Milliseconds))),
        Made(new("[\\d\\s\\W]+", RegexOptions.None, TimeSpan.FromMilliseconds(Milliseconds))),
        Made(new("\\w+@\\w+\\.com", RegexOptions.None, TimeSpan.FromMilliseconds(Milliseconds))),
        Made(new("\\D\\S\\W", RegexOptions.None, TimeSpan.FromMilliseconds(Milliseconds))),
        Made(new("\\p{L}\\p{Lu}*\\P{Nd}", RegexOptions.None, TimeSpan.FromMilliseconds(Milliseconds))),
        Made(new("\\x41\\u00e9?\\t?\\n?", RegexOptions.None, TimeSpan.FromMilliseconds(Milliseconds))),
        Made(new(".+", RegexOptions.None, TimeSpan.FromMilliseconds(Milliseconds))),
        Made(new("a$", RegexOptions.None, TimeSpan.FromMilliseconds(Milliseconds))),
        Made(new("a$\\n", RegexOptions.None, TimeSpan.FromMilliseconds(Milliseconds))),
        Made(new("a*$|a\\n", RegexOptions.None, TimeSpan.FromMilliseconds(Milliseconds))),
        Made(new("a\\Z|a\\z|.*", RegexOptions.None, TimeSpan.FromMilliseconds(Milliseconds))),
        Made(new("\\Aa+\\z", RegexOptions.None, TimeSpan.FromMilliseconds(Milliseconds))),
        Made(new("a^b|b", RegexOptions.None, TimeSpan.FromMilliseconds(Milliseconds))),
        Made(new("\\ba\\b.|\\Ba", RegexOptions.None, TimeSpan.FromMilliseconds(Milliseconds))),
        Made(new("(?<word>\\w+)( (?'other'\\w+))?", RegexOptions.None, TimeSpan.FromMilliseconds(Milliseconds))),
        Made(new("(|a)b", RegexOptions.None, TimeSpan.FromMilliseconds(Milliseconds))),
        Made(new("x*y*z*", RegexOptions.None, TimeSpan.FromMilliseconds(Milliseconds))),
        Made(new("([a-z]+\\.)*[a-z]{2,}", RegexOptions.None, TimeSpan.FromMilliseconds(Milliseconds))),
        Made(new("(?:)", RegexOptions.None, TimeSpan.FromMilliseconds(Milliseconds))),
    ];

    /// <summary>Gets the characters values are made of.</summary>
    private static string Alphabet => "aaaabbbbccdeeglnqrruxyzAZ09_-. @\n\t\r]{}\u00E9\u00A0\u200C\u200D\u0661\a\u001B\f\v\u0416\u0416\u20AC\u2003\u0100\u2028";

    /// <summary>Verifies every pattern accepts exactly the values the framework's matcher takes whole, by table, by instructions and by a table made ahead.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Matcher_AgreesWithTheFramework()
    {
        var tabled = Framework.Select(static regex => PatternCompiler.Compile(regex.ToString(), CancellationToken.None)).ToArray();
        var stepped = Framework.Select(static regex => PatternCompiler.Compile(regex.ToString(), CancellationToken.None)).ToArray();
        foreach (var pattern in stepped)
        {
            pattern.UseNoTable();
            pattern.Words = default;
            pattern.Start = string.Empty;
            pattern.End = string.Empty;
        }

        var made = Framework.Select(static regex => Ahead(regex.ToString())).ToArray();

        var values = Gen.Int[0, Alphabet.Length - 1].Select(static index => Alphabet[index]).Array[0, Longest].Select(static characters => new string(characters));
        Gen.Select(Gen.Int[0, Framework.Length - 1], values).Sample(
            pair =>
            {
                var (index, value) = pair;
                var match = Framework[index].Match(value);
                var expected = match.Success && match.Index == 0 && match.Length == value.Length ? PatternOutcome.Matched : PatternOutcome.NotMatched;
                Agree(tabled[index], value, expected, Framework[index].ToString());
                Agree(stepped[index], value, expected, Framework[index].ToString());
                Agree(made[index], value, expected, Framework[index].ToString());
            },
            iter: FuzzCounts.Iterations * (Longest * Longest));

        await Assert.That(tabled.Where(static pattern => pattern.Problem.Length > 0)).IsEmpty();
    }

    /// <summary>Makes a pattern as the source generator writes one, with only its table to match by.</summary>
    /// <param name="source">The pattern's text.</param>
    /// <returns>The pattern; compiled as usual when no finished table can be made.</returns>
    private static TextPattern Ahead(string source)
    {
        var compiled = PatternCompiler.Compile(source, CancellationToken.None);
        if (PatternTable.Create(compiled)?.Complete(CancellationToken.None) is not { } written)
        {
            return compiled;
        }

        var made = TextPattern.FromPrebuilt(written);
        made.Words = default;
        made.Start = string.Empty;
        made.End = string.Empty;
        return made;
    }

    /// <summary>Passes a matcher through, so each is written with its pattern as a constant.</summary>
    /// <param name="regex">The matcher.</param>
    /// <returns>The same matcher.</returns>
    private static Regex Made(Regex regex) => regex;

    /// <summary>Fails when the matcher's answer differs.</summary>
    /// <param name="pattern">The compiled pattern.</param>
    /// <param name="value">The value.</param>
    /// <param name="expected">The framework's answer.</param>
    /// <param name="source">The pattern's text.</param>
    /// <exception cref="InvalidOperationException">The answers differ.</exception>
    private static void Agree(TextPattern pattern, string value, PatternOutcome expected, string source)
    {
        var found = PatternMatcher.Match(pattern, value, CancellationToken.None);
        if (found.Outcome != expected)
        {
            throw new InvalidOperationException($"'{source}' on '{Uri.EscapeDataString(value)}': {found.Outcome} {found.Reason}, the framework {expected}");
        }
    }
}
