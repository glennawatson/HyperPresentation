// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Core.Patterns;
using HyperPresentation.Testing;

namespace HyperPresentation.Core.Tests.Patterns;

/// <summary>Checks what the matcher refuses, and that hostile patterns and values stay within its bounds.</summary>
public sealed class PatternBoundTests
{
    /// <summary>A value long enough that backtracking over it would not finish.</summary>
    private const int Long = 100_000;

    /// <summary>The longest random text.</summary>
    private const int RandomLength = 24;

    /// <summary>What a reason says when the step limit stopped a match.</summary>
    private const string StepsWord = "steps";

    /// <summary>Verifies an unsupported or malformed pattern is never judged, and says why.</summary>
    /// <param name="pattern">The pattern.</param>
    /// <param name="reason">Part of the reason.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("(?=a)", "lookaround")]
    [Arguments("(?<=a)b", "lookaround")]
    [Arguments("(?!a)", "lookaround")]
    [Arguments("(?>a)", "lookaround")]
    [Arguments("(?i)a", "lookaround")]
    [Arguments("(?<a-b>c)", "lookaround")]
    [Arguments("(?<>c)", "lookaround")]
    [Arguments("(?<", "lookaround")]
    [Arguments("(?<ab", "lookaround")]
    [Arguments("(a)\\1", "\\1")]
    [Arguments("\\k<a>", "\\k")]
    [Arguments("\\G", "\\G")]
    [Arguments("\\cA", "\\c")]
    [Arguments("\\q", "\\q")]
    [Arguments("a\\", "backslash")]
    [Arguments("\\x4", "hexadecimal")]
    [Arguments("\\u12g4", "hexadecimal")]
    [Arguments("\\p{IsGreek}", "Unicode category")]
    [Arguments("\\p{L", "Unicode category")]
    [Arguments("\\pL", "Unicode category")]
    [Arguments("(a|)*", "match no characters")]
    [Arguments("(a*)*b", "match no characters")]
    [Arguments("(?:\\b)+", "match no characters")]
    [Arguments("(?:(?:a?){2})*", "match no characters")]
    [Arguments("\\W+?\\B", "not match as written")]
    [Arguments("\\ba*?", "not match as written")]
    [Arguments("\\W{1,}\\B\\s", "not match as written")]
    [Arguments("*a", "repeats nothing")]
    [Arguments("a**", "repeats nothing")]
    [Arguments("^*", "repeats nothing")]
    [Arguments("a|+", "repeats nothing")]
    [Arguments("a{3,2}", "backwards")]
    [Arguments("a{1001}", "more than 1000")]
    [Arguments("a{1,99999999999}", "more than 1000")]
    [Arguments("(?:a{1000}){1000}", "too large")]
    [Arguments("(?:abcdefgh){500}", "too large")]
    [Arguments("(a", "not closed")]
    [Arguments("a)", "not open")]
    [Arguments("[a", "not closed")]
    [Arguments("[", "not closed")]
    [Arguments("[z-a]", "backwards")]
    [Arguments("[a-\\d]", "ends at a class")]
    [Arguments("[\\d-z]", "starts at a class")]
    [Arguments("[a-z-[b]]", "takes one set from another")]
    [Arguments("[a-[b]]", "takes one set from another")]
    [Arguments("[\\q]", "\\q")]
    public async Task Unsupported_IsNeverJudged(string pattern, string reason)
    {
        var compiled = PatternCompiler.Compile(pattern, CancellationToken.None);
        var result = PatternMatcher.Match(compiled, "a", CancellationToken.None);

        await Assert.That(result.Outcome).IsEqualTo(PatternOutcome.NotChecked);
        await Assert.That(result.Reason).Contains(reason);
    }

    /// <summary>Verifies patterns past the limits on length, depth and size are refused without overflowing the stack.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task OversizedPatterns_AreRefused()
    {
        var limits = PatternLimits.Default with { MaxPatternLength = Long + Long + 1, MaxProgram = Long };
        var deep = PatternCompiler.Compile($"{new string('(', Long)}a{new string(')', Long)}", limits, CancellationToken.None);
        var longer = PatternCompiler.Compile(new('a', Long), CancellationToken.None);
        var branches = PatternCompiler.Compile(string.Join('|', Enumerable.Repeat("abcdefgh", 1 + (Long / RandomLength))), limits with { MaxProgram = RandomLength }, CancellationToken.None);
        var atoms = PatternCompiler.Compile("aaaa", limits with { MaxProgram = 1 }, CancellationToken.None);

        await Assert.That(deep.Problem).Contains("inside one another");
        await Assert.That(longer.Problem).Contains("longer than");
        await Assert.That(branches.Problem).Contains("too large");
        await Assert.That(atoms.Problem).Contains("too large");
    }

    /// <summary>Verifies patterns that defeat backtracking are judged quickly, however long the value.</summary>
    /// <param name="pattern">The pattern.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("(a+)+$")]
    [Arguments("(a|a)*b")]
    [Arguments("(a|aa)+b")]
    [Arguments("(?:a?){30}a{30}.*b")]
    [Arguments("\\b(a+)+\\b!b")]
    [Arguments("([a-z]+\\s?)+\\?")]
    [Arguments("(.*a){12}b")]
    public async Task HostilePatterns_StayBounded(string pattern)
    {
        var compiled = PatternCompiler.Compile(pattern, CancellationToken.None);
        var value = $"{new string('a', Long)}!";

        // The ending every match must have would refuse this value at once; the bounds are what is under test.
        compiled.End = string.Empty;
        var limits = PatternLimits.Default with { MaxSteps = long.MaxValue, Timeout = TimeSpan.FromMinutes(1) };

        var full = PatternMatcher.Match(compiled, value, limits, CancellationToken.None);
        var budgeted = PatternMatcher.Match(compiled, value, limits with { MaxSteps = 1 + RandomLength }, CancellationToken.None);
        var timed = PatternMatcher.Match(compiled, value, limits with { Timeout = TimeSpan.Zero }, CancellationToken.None);

        await Assert.That(full.Outcome).IsEqualTo(compiled.Problem.Length == 0 ? PatternOutcome.NotMatched : PatternOutcome.NotChecked);
        await Assert.That(budgeted.Outcome).IsEqualTo(PatternOutcome.NotChecked);
        await Assert.That(budgeted.Reason).Contains(StepsWord);
        await Assert.That(timed.Outcome).IsEqualTo(PatternOutcome.NotChecked);
        await Assert.That(timed.Reason).Contains("milliseconds");

        // Following the instructions, as for a pattern too large for a table, is bounded the same way.
        compiled.UseNoTable();
        var followed = PatternMatcher.Match(compiled, value, limits with { MaxSteps = 1 + RandomLength }, CancellationToken.None);

        await Assert.That(PatternMatcher.Match(compiled, value, limits, CancellationToken.None).Outcome).IsEqualTo(full.Outcome);
        await Assert.That(followed.Reason).Contains(StepsWord);
    }

    /// <summary>Verifies the lengths a pattern can match refuse a value at once, whatever the budget.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Lengths_RefuseEarly()
    {
        var compiled = PatternCompiler.Compile("a{2,3}b?", CancellationToken.None);
        var none = PatternLimits.Default with { MaxSteps = 0 };

        await Assert.That(PatternMatcher.Match(compiled, "a", none, CancellationToken.None).Outcome).IsEqualTo(PatternOutcome.NotMatched);
        await Assert.That(PatternMatcher.Match(compiled, "aaaab", none, CancellationToken.None).Outcome).IsEqualTo(PatternOutcome.NotMatched);
        await Assert.That(compiled.Shortest).IsEqualTo(1 + 1);
        await Assert.That(compiled.Longest).IsEqualTo(1 + 1 + 1 + 1);
    }

    /// <summary>Verifies a long value of a skipping state and one outside ASCII are judged.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task LongAndForeignValues_AreJudged()
    {
        var compiled = PatternCompiler.Compile("\\w+", CancellationToken.None);
        var alternating = PatternCompiler.Compile("(?:ab)+", CancellationToken.None);
        var pairs = string.Concat(Enumerable.Repeat("ab", Long));

        // The table starts on the second use, is read from the third and passes over runs from the fourth.
        for (var use = 0; use < 1 + 1 + 1 + 1; use++)
        {
            await Assert.That(PatternMatcher.Match(compiled, new string('a', Long), CancellationToken.None).Outcome).IsEqualTo(PatternOutcome.Matched);
        }

        await Assert.That(PatternMatcher.Match(compiled, new string('\u00e9', Long), CancellationToken.None).Outcome).IsEqualTo(PatternOutcome.Matched);
        await Assert.That(PatternMatcher.Match(compiled, "aé", CancellationToken.None).Outcome).IsEqualTo(PatternOutcome.Matched);

        // A first use reads the value without a table; a busy machine is given time for it.
        var patient = PatternLimits.Default with { Timeout = TimeSpan.FromMinutes(1) };
        await Assert.That(PatternMatcher.Match(alternating, pairs, patient, CancellationToken.None).Outcome).IsEqualTo(PatternOutcome.Matched);
        await Assert.That(PatternMatcher.Match(alternating, pairs, PatternLimits.Default with { MaxSteps = 1 }, CancellationToken.None).Outcome)
            .IsEqualTo(PatternOutcome.NotChecked);
    }

    /// <summary>Verifies a match that may not add to a table, because another is, follows the instructions and agrees.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task HeldTable_IsReadAndNotAddedTo()
    {
        var compiled = PatternCompiler.Compile("[a-z]+(x|y)*\\dЖ?", CancellationToken.None);
        var first = $"{new string('a', RandomLength * RandomLength)}1";
        _ = PatternMatcher.Match(compiled, "ab1", CancellationToken.None);
        _ = PatternMatcher.Match(compiled, "ab1", CancellationToken.None);
        _ = PatternMatcher.Match(compiled, "aaa1", CancellationToken.None);
        var table = compiled.TableFor()!;

        var held = table.Claim();
        var whileHeld = PatternMatcher.Match(compiled, first, CancellationToken.None);
        var foreign = PatternMatcher.Match(compiled, "a1Ж", CancellationToken.None);
        var unsorted = table.KindOf('!');
        var scan = table.ScanFor(0);
        table.Release();

        await Assert.That(held).IsTrue();
        await Assert.That(whileHeld.Outcome).IsEqualTo(PatternOutcome.Matched);
        await Assert.That(foreign.Outcome).IsEqualTo(PatternOutcome.Matched);
        await Assert.That(unsorted).IsEqualTo(-1);
        await Assert.That(scan).IsNull();
        await Assert.That(PatternMatcher.Match(compiled, first, CancellationToken.None).Outcome).IsEqualTo(PatternOutcome.Matched);
        await Assert.That(PatternMatcher.Match(compiled, first, CancellationToken.None).Outcome).IsEqualTo(PatternOutcome.Matched);
    }

    /// <summary>Verifies a pattern that tells more characters apart than a table can, or has more states, still matches.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task PatternsPastATable_StillMatch()
    {
        const int Distinct = 70;
        const int Behind = 14;
        var letters = new string([.. Enumerable.Range(0, Distinct).Select(static index => (char)('Ā' + index))]);
        var many = PatternCompiler.Compile($"(?:{letters})+x", CancellationToken.None);
        var states = PatternCompiler.Compile($"(a|b)*a(a|b){{{Behind}}}", CancellationToken.None);
        var mixed = new string([.. Enumerable.Range(0, Long).Select(static index => ((index * index) + (index / Distinct)) % (1 + 1 + 1) == 0 ? 'b' : 'a')]);

        for (var use = 0; use < Distinct; use++)
        {
            await Assert.That(PatternMatcher.Match(many, $"{letters}x", CancellationToken.None).Outcome).IsEqualTo(PatternOutcome.Matched);
        }

        var expected = mixed[^(Behind + 1)] == 'a' ? PatternOutcome.Matched : PatternOutcome.NotMatched;
        var patient = PatternLimits.Default with { Timeout = TimeSpan.FromMinutes(1) };
        await Assert.That(PatternMatcher.Match(states, mixed, patient, CancellationToken.None).Outcome).IsEqualTo(expected);
        await Assert.That(PatternTable.Create(many)).IsNull();
        await Assert.That(PatternTable.Create(states)!.Complete(CancellationToken.None)).IsNull();
    }

    /// <summary>Verifies sets that overlap into more kinds than a table holds leave values matched all the same.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task MoreKindsThanATableHolds_StillMatch()
    {
        var compiled = PatternCompiler.Compile("([bdfhjlnp][cdghklop][efghmnop][ijklmnop])+", CancellationToken.None);
        var value = string.Concat(Enumerable.Repeat("bceidhmpfkop", RandomLength));

        for (var use = 0; use < RandomLength; use++)
        {
            await Assert.That(PatternMatcher.Match(compiled, value, CancellationToken.None).Outcome).IsEqualTo(PatternOutcome.Matched);
            await Assert.That(PatternMatcher.Match(compiled, $"{value}a", CancellationToken.None).Outcome).IsEqualTo(PatternOutcome.NotMatched);
        }

        await Assert.That(PatternTable.Create(compiled)!.Complete(CancellationToken.None)).IsNull();
        _ = compiled.TableFor()!.ScanFor(0);
    }

    /// <summary>Verifies a pattern with more places than a mask has bits is matched, and bounded, by its instructions.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ManyPlaces_AreFollowedByInstructions()
    {
        var compiled = PatternCompiler.Compile("(?:a|b){0,70}c", CancellationToken.None);
        var value = $"{new string('a', RandomLength)}c";

        var matched = PatternMatcher.Match(compiled, value, CancellationToken.None);
        var budgeted = PatternMatcher.Match(PatternCompiler.Compile("(?:a|b){0,70}c", CancellationToken.None), value, PatternLimits.Default with { MaxSteps = 1 }, CancellationToken.None);

        await Assert.That(compiled.Follows()).IsNull();
        await Assert.That(matched.Outcome).IsEqualTo(PatternOutcome.Matched);
        await Assert.That(budgeted.Reason).Contains(StepsWord);
    }

    /// <summary>Verifies compiling and matching stop when asked.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Cancellation_Stops()
    {
        var compiled = PatternCompiler.Compile("a+", CancellationToken.None);
        var cancelled = new CancellationToken(true);

        await Assert.That(() => PatternCompiler.Compile("a", cancelled)).Throws<OperationCanceledException>();
        await Assert.That(() => PatternMatcher.Match(compiled, "a", cancelled)).Throws<OperationCanceledException>();
    }

    /// <summary>Verifies no random pattern or value makes compiling or matching throw or go unbounded.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task RandomPatterns_NeverThrow()
    {
        const string Pieces = "ab()[]{}|*+?^$.\\-,:<>=!'0129dwspbBAzZxu";
        var texts = Gen.Int[0, Pieces.Length - 1].Select(static index => Pieces[index]).Array[0, RandomLength].Select(static characters => new string(characters));

        Gen.Select(texts, texts).Sample(
            static pair =>
            {
                var (pattern, value) = pair;
                var compiled = PatternCompiler.Compile(pattern, CancellationToken.None);
                var result = PatternMatcher.Match(compiled, value, CancellationToken.None);
                if ((result.Outcome == PatternOutcome.NotChecked) != (result.Reason.Length > 0))
                {
                    throw new InvalidOperationException(pattern);
                }
            },
            iter: FuzzCounts.Iterations * RandomLength * RandomLength);

        await Assert.That(texts).IsNotNull();
    }
}
