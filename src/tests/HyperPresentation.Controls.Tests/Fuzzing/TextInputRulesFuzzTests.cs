// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers;
using System.Globalization;
using System.Text;
using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Core.Input;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>
/// Checks a text field's rules against a model written with the framework's own string and text element APIs: random text made of
/// surrogate pairs, combining marks, lone surrogates and long pastes goes through typing, edits from code, and a mask and a handler
/// together with the rules.
/// </summary>
public sealed class TextInputRulesFuzzTests
{
    /// <summary>The most steps in a case.</summary>
    private const int MostSteps = 12;

    /// <summary>The most parts a text has.</summary>
    private const int MostParts = 10;

    /// <summary>The most text elements a limit allows.</summary>
    private const int MostLimit = 8;

    /// <summary>The number of repeats that makes a paste longer than the stack buffer.</summary>
    private const int LongRepeat = 400;

    /// <summary>The most places a step may pick.</summary>
    private const int MostPicks = 20;

    /// <summary>The character typed when a step has no text to type.</summary>
    private const char Fallback = 'a';

    /// <summary>The largest code point.</summary>
    private const int LastCodePoint = 0x10FFFF;

    /// <summary>The parts texts are made of: letters in both cases, digits, a mark on its own, an accented letter, pairs, a lone half and a break.</summary>
    private static readonly string[] Parts = ["a", "B", "7", " ", "-", "é", "́", "\U0001F600", "\U00010428", "\uD800", "\n", "ß", "f", "G"];

    /// <summary>The allowed-character texts a case may use; the first allows any.</summary>
    private static readonly string[] Lists = [string.Empty, "a-f0-9", "A-Za-z", "0-9\\-", "\U0001F600-\U0001F64F7", "é-̂"];

    /// <summary>The masks a case may use.</summary>
    private static readonly string[] Masks = ["000", "LLL", "AAAA", "(00) 00", "&&", "99L"];

    /// <summary>What a step does.</summary>
    private enum StepKind
    {
        /// <summary>Types one character.</summary>
        Type = 0,

        /// <summary>Pastes a text.</summary>
        Paste = 1,

        /// <summary>Edits the whole text from code.</summary>
        Edit = 2,

        /// <summary>Presses Back.</summary>
        Back = 3,

        /// <summary>Presses Delete.</summary>
        Delete = 4,
    }

    /// <summary>Gets rules: a limit, a case, a named set and an allowed list.</summary>
    private static Gen<RuleCase> Rules { get; } = Gen.Select(
        Gen.Int[-1, MostLimit],
        Gen.Enum<TextCasing>(),
        Gen.Enum<TextCharacterSet>(),
        Gen.Int[0, Lists.Length - 1],
        static (limit, casing, set, list) => new RuleCase(limit, casing, set, Lists[list]));

    /// <summary>Gets texts of random parts, sometimes repeated until they are longer than the stack buffer.</summary>
    private static Gen<string> Texts { get; } = Gen.Select(Gen.Int[0, Parts.Length - 1].Array[0, MostParts], Gen.Bool, static (picks, repeated) =>
    {
        var text = string.Concat(picks.Select(static pick => Parts[pick]));
        return repeated && text.Length > 0 ? string.Concat(Enumerable.Repeat(text, LongRepeat)) : text;
    });

    /// <summary>Gets steps: type, paste, edit from code, or press Back or Delete, over a selection picked by two places.</summary>
    private static Gen<Step> Steps { get; } =
        Gen.Select(Gen.Enum<StepKind>(), Texts, Gen.Int[0, MostPicks], Gen.Int[0, MostPicks], static (kind, text, first, second) => new Step(kind, text, first, second));

    /// <summary>Gets cases: rules and the steps made under them.</summary>
    private static Gen<Run> Runs { get; } = Gen.Select(Rules, Steps.Array[0, MostSteps], static (rules, steps) => new Run(rules, steps));

    /// <summary>Verifies typing, pasting and edits from code leave what a model of the rules says, with the caret and selection inside the text.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Edits_LeaveWhatTheRulesAllow()
    {
        var cases = 0;
        Runs.Sample(
            run =>
            {
                _ = Interlocked.Increment(ref cases);
                return FollowsModel(run);
            },
            print: Print,
            iter: FuzzCounts.Iterations);

        await Assert.That(cases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies a field with a mask and rules keeps its mask's length and holds only characters that pass the rules.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Mask_WithRules_KeepsItsShapeAndTheRules()
    {
        var cases = 0;
        Gen.Select(Runs, Gen.Int[0, Masks.Length - 1], static (run, mask) => new MaskRun(run, Masks[mask])).Sample(
            run =>
            {
                _ = Interlocked.Increment(ref cases);
                return KeepsMaskAndRules(run);
            },
            print: static run => $"{run.Mask} {Print(run.Run)}",
            iter: FuzzCounts.Iterations);

        await Assert.That(cases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies a handler that accepts changes nothing, one that refuses changes nothing either, and one that replaces still keeps the rules.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Handler_AcceptsRefusesAndReplacesWithinTheRules()
    {
        var cases = 0;
        Gen.Select(Runs, Texts, static (run, replacement) => new HandlerRun(run, replacement)).Sample(
            run =>
            {
                _ = Interlocked.Increment(ref cases);
                return HandlerBehaves(run);
            },
            print: static run => $"{Print(run.Run)} replace {run.Replacement.Length} characters",
            iter: FuzzCounts.Iterations);

        await Assert.That(cases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies every edit a handler is shown fits its texts and never cuts a surrogate pair.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Handler_IsShownEditsThatFitTheirTexts()
    {
        var cases = 0;
        Runs.Sample(
            run =>
            {
                _ = Interlocked.Increment(ref cases);
                return EditsFit(run);
            },
            print: Print,
            iter: FuzzCounts.Iterations);

        await Assert.That(cases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies a parsed list holds exactly the code points its runs and characters name, including escaped dashes and backslashes.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task CharacterRanges_HoldExactlyWhatTheTextNames()
    {
        var cases = 0;
        var point = Gen.Int[0, LastCodePoint].Where(Rune.IsValid);
        var span = Gen.Select(point, point, Gen.Bool, static (first, last, single) => new Span(first, single ? first : last));
        Gen.Select(span.Array[0, MostSteps], point.Array[0, MostSteps], static (spans, probes) => new RangeCase(spans, probes)).Sample(
            ranges =>
            {
                _ = Interlocked.Increment(ref cases);
                return RangesAgree(ranges);
            },
            print: static ranges => string.Join(';', ranges.Spans.Select(static s => $"{s.First:X}-{s.Last:X}")),
            iter: FuzzCounts.Iterations);

        await Assert.That(cases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Describes a case for a failure message.</summary>
    /// <param name="run">The case.</param>
    /// <returns>The description.</returns>
    private static string Print(Run run) =>
        $"{run.Rules} {string.Join(';', run.Steps.Select(static step => $"{step.Kind}:{step.Text.Length}:{step.First}:{step.Second}:{Escaped(step.Text)}"))}";

    /// <summary>Writes a text with its code units in hex, so a failure shows what a lone surrogate was.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The text, cut short.</returns>
    private static string Escaped(string text) => string.Concat(text.Take(MostParts).Select(static c => $"\\u{(int)c:X4}"));

    /// <summary>Builds the field a case describes.</summary>
    /// <param name="rules">The rules.</param>
    /// <returns>The field.</returns>
    private static TextField FieldOf(RuleCase rules) =>
        new() { MaxLength = rules.Limit, Casing = rules.Casing, CharacterSet = rules.Set, AllowedCharacters = rules.List };

    /// <summary>Gets whether any rule is set.</summary>
    /// <param name="rules">The rules.</param>
    /// <returns><see langword="true"/> when one is.</returns>
    private static bool IsActive(RuleCase rules) =>
        rules.Limit > 0 || rules.Casing != TextCasing.None || rules.Set != TextCharacterSet.Any || rules.List.Length > 0;

    /// <summary>Runs a case's steps through a field and a model, comparing after each.</summary>
    /// <param name="run">The case.</param>
    /// <returns><see langword="true"/> when they agree and the invariants hold.</returns>
    private static bool FollowsModel(Run run)
    {
        using var field = FieldOf(run.Rules);
        var model = new Model(string.Empty, 0, 0);
        foreach (var step in run.Steps)
        {
            model = Apply(field, run.Rules, model, step);
            var low = Math.Min(model.Anchor, model.Caret);
            if (field.Text != model.Text || field.Caret != model.Caret || field.SelectionStart != low
                || field.SelectionLength != Math.Max(model.Anchor, model.Caret) - low || !Invariants(field, run.Rules))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Makes one step on the field and works out what the model says it leaves.</summary>
    /// <param name="field">The field.</param>
    /// <param name="rules">The rules.</param>
    /// <param name="model">The model before.</param>
    /// <param name="step">The step.</param>
    /// <returns>The model after.</returns>
    private static Model Apply(TextField field, RuleCase rules, Model model, Step step)
    {
        var from = At(model.Text, step.First);
        var to = At(model.Text, step.Second);
        var selected = new Model(model.Text, Math.Min(from, to), Math.Max(from, to));
        field.Select(selected.Anchor, selected.Caret - selected.Anchor);
        switch (step.Kind)
        {
            case StepKind.Paste:
            {
                var pasted = step.Text.Replace('\n', ' ');
                ElementTextInput.Paste(field, pasted);
                return pasted.Length == 0 ? selected : Insert(selected, rules, pasted);
            }

            case StepKind.Type:
            {
                var typed = FirstRune(step.Text);
                ElementTextInput.Insert(field, typed);
                return Insert(selected, rules, typed.ToString());
            }

            case StepKind.Edit:
            {
                field.Edit(step.Text, int.MaxValue);
                var whole = Shape(rules, step.Text, string.Empty, string.Empty);
                return new(whole, whole.Length, whole.Length);
            }

            case StepKind.Back:
            {
                _ = ElementTextInput.Key(field, Key.Back);
                return Resync(field);
            }

            default:
            {
                _ = ElementTextInput.Key(field, Key.Delete);
                return Resync(field);
            }
        }
    }

    /// <summary>Takes the field's own state as the model's, for a step the model does not follow.</summary>
    /// <param name="field">The field.</param>
    /// <returns>The model.</returns>
    private static Model Resync(TextField field) => new(field.Text, field.SelectionStart, field.SelectionStart + field.SelectionLength);

    /// <summary>Gets the first character of a text, or a plain letter when it has none that is whole.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The character.</returns>
    private static Rune FirstRune(string text) =>
        Rune.DecodeFromUtf16(text, out var rune, out _) == OperationStatus.Done ? rune : new(Fallback);

    /// <summary>Works out what typing or pasting a text over a model's selection leaves.</summary>
    /// <param name="model">The model, whose anchor and caret are the selection with the anchor first.</param>
    /// <param name="rules">The rules.</param>
    /// <param name="insert">The text.</param>
    /// <returns>The model after.</returns>
    private static Model Insert(Model model, RuleCase rules, string insert)
    {
        var prefix = model.Text[..model.Anchor];
        var suffix = model.Text[model.Caret..];
        if (!IsActive(rules))
        {
            var plain = prefix.Length + insert.Length;
            return new(string.Concat(prefix, insert, suffix), plain, plain);
        }

        var filtered = Filter(rules, insert);
        var kept = Cut(rules, filtered, prefix, suffix);
        if (kept.Length == 0 && insert.Length != 0)
        {
            return model;
        }

        var caret = prefix.Length + kept.Length;
        return new(string.Concat(prefix, kept, suffix), caret, caret);
    }

    /// <summary>Works out a whole text as the rules leave it.</summary>
    /// <param name="rules">The rules.</param>
    /// <param name="text">The text.</param>
    /// <param name="prefix">The text before it.</param>
    /// <param name="suffix">The text after it.</param>
    /// <returns>The text kept, with the prefix and suffix around it.</returns>
    private static string Shape(RuleCase rules, string text, string prefix, string suffix) =>
        IsActive(rules) ? string.Concat(prefix, Cut(rules, Filter(rules, text), prefix, suffix), suffix) : string.Concat(prefix, text, suffix);

    /// <summary>Cuts text that has been filtered to the room a limit leaves round it, at a text element.</summary>
    /// <param name="rules">The rules.</param>
    /// <param name="filtered">The text.</param>
    /// <param name="prefix">The text before it.</param>
    /// <param name="suffix">The text after it.</param>
    /// <returns>The part that fits.</returns>
    private static string Cut(RuleCase rules, string filtered, string prefix, string suffix)
    {
        if (rules.Limit <= 0)
        {
            return filtered;
        }

        var room = Math.Max(0, rules.Limit - Elements(prefix) - Elements(suffix));
        var cut = new StringBuilder();
        var enumerator = StringInfo.GetTextElementEnumerator(filtered);
        for (var taken = 0; taken < room && enumerator.MoveNext(); taken++)
        {
            _ = cut.Append(enumerator.GetTextElement());
        }

        return cut.ToString();
    }

    /// <summary>Counts text elements with the framework's enumerator.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The count.</returns>
    private static int Elements(string text) => new StringInfo(text).LengthInTextElements;

    /// <summary>Leaves out the runes the rules do not allow, and gives the rest their case.</summary>
    /// <param name="rules">The rules.</param>
    /// <param name="text">The text.</param>
    /// <returns>What is left.</returns>
    private static string Filter(RuleCase rules, string text)
    {
        var list = rules.List.Length == 0 ? null : CharacterRanges.Parse(rules.List);
        var kept = new StringBuilder();
        var at = 0;
        while (at < text.Length)
        {
            var status = Rune.DecodeFromUtf16(text.AsSpan(at), out var rune, out var used);
            at += used;
            var cased = Cased(rules.Casing, rune);
            if (status == OperationStatus.Done && SetHolds(rules.Set, cased) && (list is null || list.Contains(cased)))
            {
                _ = kept.Append(cased.ToString());
            }
        }

        return kept.ToString();
    }

    /// <summary>Gives a rune its case with the framework's own methods.</summary>
    /// <param name="casing">The case.</param>
    /// <param name="rune">The rune.</param>
    /// <returns>The rune in that case.</returns>
    private static Rune Cased(TextCasing casing, Rune rune) => casing switch
    {
        TextCasing.Upper => Rune.ToUpperInvariant(rune),
        TextCasing.Lower => Rune.ToLowerInvariant(rune),
        _ => rune,
    };

    /// <summary>Says whether a rune is in a named set, written out again without the field's own helper.</summary>
    /// <param name="set">The set.</param>
    /// <param name="rune">The rune.</param>
    /// <returns><see langword="true"/> when it is.</returns>
    private static bool SetHolds(TextCharacterSet set, Rune rune) => set switch
    {
        TextCharacterSet.Digits => rune.Value is >= '0' and <= '9',
        TextCharacterSet.Hexadecimal => rune.Value is (>= '0' and <= '9') or (>= 'a' and <= 'f') or (>= 'A' and <= 'F'),
        TextCharacterSet.PrintableAscii => rune.Value is >= ' ' and <= '~',
        TextCharacterSet.Any => true,
        _ => UnicodeSetHolds(set, rune),
    };

    /// <summary>Says whether a rune is in a named set that is decided by its Unicode category.</summary>
    /// <param name="set">The set.</param>
    /// <param name="rune">The rune.</param>
    /// <returns><see langword="true"/> when it is.</returns>
    private static bool UnicodeSetHolds(TextCharacterSet set, Rune rune) => set switch
    {
        TextCharacterSet.Letters => IsLetterOrMark(rune),
        TextCharacterSet.LettersOrDigits => IsLetterOrMark(rune) || IsDecimalDigit(rune),
        _ => IsDecimalDigit(rune) || rune.Value is '-' or '+' or '.' or ',' or '\'' or ' ',
    };

    /// <summary>Says whether a rune is a letter or a mark that joins one, by its Unicode category.</summary>
    /// <param name="rune">The rune.</param>
    /// <returns><see langword="true"/> when it is.</returns>
    private static bool IsLetterOrMark(Rune rune) =>
        Rune.IsLetter(rune) || Rune.GetUnicodeCategory(rune) is UnicodeCategory.NonSpacingMark or UnicodeCategory.SpacingCombiningMark or UnicodeCategory.EnclosingMark;

    /// <summary>Says whether a rune is a decimal digit of any script, by its Unicode category.</summary>
    /// <param name="rune">The rune.</param>
    /// <returns><see langword="true"/> when it is.</returns>
    private static bool IsDecimalDigit(Rune rune) => Rune.GetUnicodeCategory(rune) == UnicodeCategory.DecimalDigitNumber;

    /// <summary>Picks a place in a text that is the start of a text element, or its end.</summary>
    /// <param name="text">The text.</param>
    /// <param name="pick">The pick.</param>
    /// <returns>The place.</returns>
    private static int At(string text, int pick)
    {
        int[] stops = [.. StringInfo.ParseCombiningCharacters(text).Append(text.Length)];
        return stops[pick % stops.Length];
    }

    /// <summary>Checks what must hold of the field whatever was done: the caret and selection are inside the text, and an active rule's promises hold.</summary>
    /// <param name="field">The field.</param>
    /// <param name="rules">The rules.</param>
    /// <returns><see langword="true"/> when it all holds.</returns>
    private static bool Invariants(TextField field, RuleCase rules)
    {
        var text = field.Text;
        var inside = field.Caret >= 0 && field.Caret <= text.Length && field.SelectionStart >= 0 && field.SelectionStart + field.SelectionLength <= text.Length;
        if (!IsActive(rules))
        {
            return inside;
        }

        var short_ = rules.Limit <= 0 || Elements(text) <= rules.Limit;
        return inside && short_ && Filter(rules with { Limit = 0 }, text) == text;
    }

    /// <summary>Runs a case with a mask and checks the mask's length and the rules hold.</summary>
    /// <param name="run">The case.</param>
    /// <returns><see langword="true"/> when they hold.</returns>
    private static bool KeepsMaskAndRules(MaskRun run)
    {
        using var field = FieldOf(run.Run.Rules);
        field.Mask = run.Mask;
        var slots = field.Text.Length;
        foreach (var step in run.Run.Steps)
        {
            field.MoveCaret(At(field.Text, step.First));
            Drive(field, step);
            if (field.Text.Length != slots || !EnteredHold(field.EnteredText, run.Run.Rules))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Checks the characters typed into a mask pass the rules and are in the case asked for.</summary>
    /// <param name="entered">The characters typed into the mask.</param>
    /// <param name="rules">The rules.</param>
    /// <returns><see langword="true"/> when they do.</returns>
    private static bool EnteredHold(string entered, RuleCase rules)
    {
        var list = rules.List.Length == 0 ? null : CharacterRanges.Parse(rules.List);
        foreach (var rune in entered.EnumerateRunes())
        {
            if (Cased(rules.Casing, rune) != rune || !SetHolds(rules.Set, rune) || (list is not null && !list.Contains(rune)))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Checks the three kinds of handler against a field with none.</summary>
    /// <param name="run">The case.</param>
    /// <returns><see langword="true"/> when they behave as their answers say.</returns>
    private static bool HandlerBehaves(HandlerRun run)
    {
        using var plain = FieldOf(run.Run.Rules);
        using var accepting = FieldOf(run.Run.Rules);
        using var refusing = FieldOf(run.Run.Rules);
        using var replacing = FieldOf(run.Run.Rules);
        accepting.EditHandler = static (in _) => TextEditVerdict.Accept;
        refusing.EditHandler = static (in _) => TextEditVerdict.Refuse;
        var replacement = run.Replacement;
        replacing.EditHandler = (in _) => TextEditVerdict.Replace(replacement);
        foreach (var step in run.Run.Steps)
        {
            Drive(plain, step);
            Drive(accepting, step);
            Drive(refusing, step);
            Drive(replacing, step);
            if (!Same(plain, accepting) || refusing.Text.Length != 0 || !Invariants(replacing, run.Run.Rules))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Does a step on a field without a model.</summary>
    /// <param name="field">The field.</param>
    /// <param name="step">The step.</param>
    private static void Drive(TextField field, Step step)
    {
        var from = At(field.Text, step.First);
        var to = At(field.Text, step.Second);
        field.Select(Math.Min(from, to), Math.Abs(to - from));
        switch (step.Kind)
        {
            case StepKind.Paste:
            {
                ElementTextInput.Paste(field, step.Text.Replace('\n', ' '));
                break;
            }

            case StepKind.Type:
            {
                ElementTextInput.Insert(field, FirstRune(step.Text));
                break;
            }

            case StepKind.Edit:
            {
                field.Edit(step.Text, step.Second);
                break;
            }

            case StepKind.Back:
            {
                _ = ElementTextInput.Key(field, Key.Back);
                break;
            }

            default:
            {
                _ = ElementTextInput.Key(field, Key.Delete);
                break;
            }
        }
    }

    /// <summary>Gets whether two fields hold the same text, caret and selection.</summary>
    /// <param name="first">One field.</param>
    /// <param name="second">The other.</param>
    /// <returns><see langword="true"/> when they do.</returns>
    private static bool Same(TextField first, TextField second) =>
        first.Text == second.Text && first.Caret == second.Caret && first.SelectionStart == second.SelectionStart && first.SelectionLength == second.SelectionLength;

    /// <summary>Checks every edit a handler is shown joins its texts back together and cuts no surrogate pair.</summary>
    /// <param name="run">The case.</param>
    /// <returns><see langword="true"/> when every edit fits.</returns>
    private static bool EditsFit(Run run)
    {
        var fits = true;
        using var field = FieldOf(run.Rules);
        field.EditHandler = (in edit) =>
        {
            fits &= Fits(in edit);
            return TextEditVerdict.Accept;
        };
        foreach (var step in run.Steps)
        {
            Drive(field, step);
        }

        return fits;
    }

    /// <summary>Checks one edit.</summary>
    /// <param name="edit">The edit.</param>
    /// <returns><see langword="true"/> when its texts and numbers agree.</returns>
    private static bool Fits(in TextEdit edit)
    {
        var joined = string.Concat(edit.Before.AsSpan(0, edit.Start), edit.Inserted, edit.Before.AsSpan(edit.Start + edit.Length));
        var end = edit.Start + edit.Length;
        var wholeStart = edit.Start >= edit.Before.Length || !char.IsLowSurrogate(edit.Before[edit.Start]);
        var wholeEnd = end >= edit.Before.Length || !char.IsLowSurrogate(edit.Before[end]);
        return joined == edit.After && wholeStart && wholeEnd && edit.Removed.Length == edit.Length;
    }

    /// <summary>Checks a parsed list against the ranges it was written from.</summary>
    /// <param name="ranges">The case.</param>
    /// <returns><see langword="true"/> when they agree.</returns>
    private static bool RangesAgree(RangeCase ranges)
    {
        var written = new StringBuilder();
        foreach (var span in ranges.Spans)
        {
            _ = written.Append(Written(span.First));
            if (span.Last != span.First)
            {
                _ = written.Append('-').Append(Written(span.Last));
            }
        }

        var parsed = CharacterRanges.Parse(written.ToString());
        var probes = ranges.Probes.Concat(ranges.Spans.SelectMany(static s => new[] { s.First, s.Last, s.First - 1, s.Last + 1 }));
        return probes.All(probe => parsed.Contains(probe) == Array.Exists(ranges.Spans, span => probe >= Math.Min(span.First, span.Last) && probe <= Math.Max(span.First, span.Last)));
    }

    /// <summary>Writes a code point so it stands for itself in an allowed list.</summary>
    /// <param name="codePoint">The code point.</param>
    /// <returns>The characters.</returns>
    private static string Written(int codePoint)
    {
        var text = char.ConvertFromUtf32(codePoint);
        return text is "-" or "\\" ? $"\\{text}" : text;
    }

    /// <summary>The rules of a case.</summary>
    /// <param name="Limit">The most text elements.</param>
    /// <param name="Casing">The case.</param>
    /// <param name="Set">The named set.</param>
    /// <param name="List">The allowed characters.</param>
    private sealed record RuleCase(int Limit, TextCasing Casing, TextCharacterSet Set, string List);

    /// <summary>One step of a case.</summary>
    /// <param name="Kind">What the step does.</param>
    /// <param name="Text">The text it uses.</param>
    /// <param name="First">One place it picks.</param>
    /// <param name="Second">Another place it picks.</param>
    private sealed record Step(StepKind Kind, string Text, int First, int Second);

    /// <summary>A case: rules and the steps made under them.</summary>
    /// <param name="Rules">The rules.</param>
    /// <param name="Steps">The steps.</param>
    private sealed record Run(RuleCase Rules, Step[] Steps);

    /// <summary>A case with a mask.</summary>
    /// <param name="Run">The case.</param>
    /// <param name="Mask">The mask.</param>
    private sealed record MaskRun(Run Run, string Mask);

    /// <summary>A case with a handler that replaces.</summary>
    /// <param name="Run">The case.</param>
    /// <param name="Replacement">The text the handler gives.</param>
    private sealed record HandlerRun(Run Run, string Replacement);

    /// <summary>What a model holds of a field.</summary>
    /// <param name="Text">The text.</param>
    /// <param name="Anchor">The selection's first end.</param>
    /// <param name="Caret">The selection's second end, which is the caret.</param>
    private sealed record Model(string Text, int Anchor, int Caret);

    /// <summary>A run of code points.</summary>
    /// <param name="First">One end.</param>
    /// <param name="Last">The other end.</param>
    private sealed record Span(int First, int Last);

    /// <summary>A list of runs and the points asked about.</summary>
    /// <param name="Spans">The runs.</param>
    /// <param name="Probes">The points.</param>
    private sealed record RangeCase(Span[] Spans, int[] Probes);
}
