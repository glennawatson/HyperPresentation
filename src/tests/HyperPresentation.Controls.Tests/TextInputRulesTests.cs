// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Text;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Core.Input;
using HyperPresentation.Testing;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks the rules a text field puts typing, pasting and text set from code through: a limit, a case, allowed characters and a handler.</summary>
public sealed class TextInputRulesTests
{
    /// <summary>A letter and its accent written as two characters.</summary>
    private const string AccentedE = "é";

    /// <summary>A character outside the Basic Multilingual Plane.</summary>
    private const string Smile = "\U0001F600";

    /// <summary>A text of digits that a digit rule cuts down.</summary>
    private const string Descending = "98765";

    /// <summary>The buffer length the tests give a shaped insert as its stack buffer.</summary>
    private const int StackSize = 256;

    /// <summary>Verifies each named set takes the characters it names and leaves out the rest.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Allows_EachNamedSet_TakesItsCharacters()
    {
        await Assert.That(Passes(TextCharacterSet.Any, '!')).IsTrue();
        await Assert.That(Passes(TextCharacterSet.Digits, '7')).IsTrue();
        await Assert.That(Passes(TextCharacterSet.Digits, '٧')).IsFalse();
        await Assert.That(Passes(TextCharacterSet.Letters, 'é')).IsTrue();
        await Assert.That(Passes(TextCharacterSet.Letters, '́')).IsTrue();
        await Assert.That(Passes(TextCharacterSet.Letters, '5')).IsFalse();
        await Assert.That(Passes(TextCharacterSet.LettersOrDigits, '5')).IsTrue();
        await Assert.That(Passes(TextCharacterSet.LettersOrDigits, 'q')).IsTrue();
        await Assert.That(Passes(TextCharacterSet.LettersOrDigits, '-')).IsFalse();
        await Assert.That(Passes(TextCharacterSet.Hexadecimal, 'f')).IsTrue();
        await Assert.That(Passes(TextCharacterSet.Hexadecimal, 'G')).IsFalse();
        await Assert.That(Passes(TextCharacterSet.Hexadecimal, 'é')).IsFalse();
        await Assert.That(Passes(TextCharacterSet.DecimalNumber, '.')).IsTrue();
        await Assert.That(Passes(TextCharacterSet.DecimalNumber, 'x')).IsFalse();
        await Assert.That(Passes(TextCharacterSet.PrintableAscii, '~')).IsTrue();
        await Assert.That(Passes(TextCharacterSet.PrintableAscii, 'é')).IsFalse();
        await Assert.That(Passes(TextCharacterSet.PrintableAscii, '\t')).IsFalse();
        await Assert.That(Passes((TextCharacterSet)(-1), '\t')).IsTrue();
    }

    /// <summary>Verifies the allowed characters are read as characters, runs, escapes and a dash at either end.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Parse_ReadsCharactersRunsAndEscapes()
    {
        var plain = CharacterRanges.Parse("a-cx");
        var dashes = CharacterRanges.Parse("-0-2-");
        var escaped = CharacterRanges.Parse("0-9\\-");
        var backwards = CharacterRanges.Parse("z-x");
        var wide = CharacterRanges.Parse("Ā-Ȁ\U0001F600-\U0001F64F");
        var broken = CharacterRanges.Parse("\uD800-a\\");
        var none = CharacterRanges.Parse(string.Empty);
        var joined = CharacterRanges.Parse("a-cb-e");
        var runs = joined.Runs.Length;
        var run = joined.Runs[0];

        await Assert.That(plain.Contains('b')).IsTrue();
        await Assert.That(plain.Contains('x')).IsTrue();
        await Assert.That(plain.Contains('d')).IsFalse();
        await Assert.That(dashes.Contains('-')).IsTrue();
        await Assert.That(dashes.Contains('1')).IsTrue();
        await Assert.That(escaped.Contains('-')).IsTrue();
        await Assert.That(escaped.Contains('5')).IsTrue();
        await Assert.That(backwards.Contains('y')).IsTrue();
        await Assert.That(wide.Contains(RuneOf(0x150))).IsTrue();
        await Assert.That(wide.Contains(0x1F610)).IsTrue();
        await Assert.That(wide.Contains(0x300)).IsFalse();
        await Assert.That(wide.Contains(-1)).IsFalse();
        await Assert.That(wide.Contains(0x70)).IsFalse();
        await Assert.That(broken.Contains('a')).IsFalse();
        await Assert.That(none.Contains('a')).IsFalse();
        await Assert.That(runs).IsEqualTo(1);
        await Assert.That(run).IsEqualTo(new('a', 'e'));
        await Assert.That(CharacterRanges.Parse("\\").Contains('\\')).IsTrue();
    }

    /// <summary>Verifies parsing refuses a missing text.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Parse_NullText_IsRefused() =>
        await Assert.That(static () => CharacterRanges.Parse(null!)).Throws<ArgumentNullException>();

    /// <summary>Verifies text elements are counted, not UTF-16 characters or code points.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Elements_CountsWhatAReaderSeesAsOneCharacter()
    {
        await Assert.That(TextInputRules.Elements(string.Empty)).IsEqualTo(0);
        await Assert.That(TextInputRules.Elements("abc")).IsEqualTo("abc".Length);
        await Assert.That(TextInputRules.Elements(Smile)).IsEqualTo(1);
        await Assert.That(TextInputRules.Elements($"{AccentedE}a")).IsEqualTo(Smile.Length);
    }

    /// <summary>Verifies characters take the case asked for, with a pair above the basic plane taken whole.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Cased_GivesTheCaseAskedFor()
    {
        await Assert.That(TextInputRules.Cased(TextCasing.Upper, RuneOf('a'))).IsEqualTo(RuneOf('A'));
        await Assert.That(TextInputRules.Cased(TextCasing.Lower, RuneOf('A'))).IsEqualTo(RuneOf('a'));
        await Assert.That(TextInputRules.Cased(TextCasing.None, RuneOf('A'))).IsEqualTo(RuneOf('A'));
        await Assert.That(TextInputRules.Cased(TextCasing.Upper, RuneOf(0x10428))).IsEqualTo(RuneOf(0x10400));
        await Assert.That(TextInputRules.Cased(TextCasing.Upper, 'i')).IsEqualTo('I');
        await Assert.That(TextInputRules.Cased(TextCasing.Lower, 'I')).IsEqualTo('i');
        await Assert.That(TextInputRules.Cased(TextCasing.None, 'I')).IsEqualTo('I');
    }

    /// <summary>Verifies the room an edit has counts text elements outside the part it replaces.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Room_CountsTextElementsOutsideTheReplacedPart()
    {
        const int Limit = 3;
        const int Wide = 1_000;
        var limited = new TextRules(Limit, TextCasing.None, TextCharacterSet.Any, null);
        const string text = $"{AccentedE}ab{Smile}";
        var endOfBasics = AccentedE.Length + "ab".Length;

        await Assert.That(TextInputRules.Room(TextRules.None, text, 0, 0, Wide)).IsEqualTo(int.MaxValue);
        await Assert.That(TextInputRules.Room(limited, "ab", 1, 1, 1)).IsEqualTo(int.MaxValue);
        await Assert.That(TextInputRules.Room(limited, text, endOfBasics, endOfBasics, 1)).IsEqualTo(0);
        await Assert.That(TextInputRules.Room(limited, text, 0, AccentedE.Length + 1, 1)).IsEqualTo(1);
    }

    /// <summary>Verifies shaping leaves out what the rules refuse, cases letters, cuts at the limit on a text element and reports why.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Shape_AppliesEveryRuleAndSaysWhy()
    {
        const int Limit = 3;
        var rules = new TextRules(Limit, TextCasing.Upper, TextCharacterSet.Letters, null);
        var buffer = new char[StackSize];

        var kept = TextInputRules.Shape(rules, $"a1b\uD800c{AccentedE}d", buffer, false, Limit, out var refused);
        var first = new string(buffer, 0, kept);
        var cut = TextInputRules.Shape(rules, $"{Smile}ab", buffer, false, 1, out var lengthOnly);
        var lines = TextInputRules.Shape(rules, "a\nb", buffer, true, int.MaxValue, out var lineRefusal);
        var noLines = TextInputRules.Shape(rules, "a\nb", buffer, false, int.MaxValue, out var noLineRefusal);
        var accented = TextInputRules.Shape(new(1, TextCasing.None, TextCharacterSet.Any, null), $"{AccentedE}x", buffer, false, 1, out var onlyLength);

        await Assert.That(first).IsEqualTo("ABC");
        await Assert.That(refused).IsEqualTo(TextRefusal.Character | TextRefusal.Length);
        await Assert.That(cut).IsEqualTo(1);
        await Assert.That(lengthOnly).IsEqualTo(TextRefusal.Character | TextRefusal.Length);
        await Assert.That(lines).IsEqualTo("a\nb".Length);
        await Assert.That(lineRefusal).IsEqualTo(TextRefusal.None);
        await Assert.That(noLines).IsEqualTo("ab".Length);
        await Assert.That(noLineRefusal).IsEqualTo(TextRefusal.Character);
        await Assert.That(accented).IsEqualTo(AccentedE.Length);
        await Assert.That(onlyLength).IsEqualTo(TextRefusal.Length);
    }

    /// <summary>Verifies a whole text is shaped, and comes back as the same string when nothing changes.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Shape_WholeText_ReturnsTheTextWhenNothingChanges()
    {
        const string Same = "abc";
        const int Roomy = 5;
        const int Tight = 2;
        var rules = new TextRules(Tight, TextCasing.None, TextCharacterSet.Any, null);
        var longText = new string('a', StackSize + Tight);

        await Assert.That(ReferenceEquals(TextInputRules.Shape(TextRules.None, Same, false), Same)).IsTrue();
        await Assert.That(ReferenceEquals(TextInputRules.Shape(rules, string.Empty, false), string.Empty)).IsTrue();
        await Assert.That(ReferenceEquals(TextInputRules.Shape(new(Roomy, TextCasing.None, TextCharacterSet.Any, null), Same, false), Same)).IsTrue();
        await Assert.That(TextInputRules.Shape(rules, Same, false)).IsEqualTo("ab");
        await Assert.That(TextInputRules.Shape(rules, longText, false)).IsEqualTo("aa");
        await Assert.That(TextInputRules.Shape(new(0, TextCasing.Upper, TextCharacterSet.Any, null), longText, false)).IsEqualTo(new('A', longText.Length));
    }

    /// <summary>Verifies a set and a list of allowed characters must both pass.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Allows_Rules_NeedBothTheSetAndTheList()
    {
        var rules = new TextRules(0, TextCasing.None, TextCharacterSet.Digits, CharacterRanges.Parse("0-5"));

        await Assert.That(TextInputRules.Allows(rules, RuneOf('3'))).IsTrue();
        await Assert.That(TextInputRules.Allows(rules, RuneOf('7'))).IsFalse();
        await Assert.That(TextInputRules.Allows(rules, RuneOf('a'))).IsFalse();
        await Assert.That(static () => TextInputRules.Allows(null!, RuneOf('a'))).Throws<ArgumentNullException>();
    }

    /// <summary>Verifies typing stops at the limit and never splits a text element, and a field with no limit takes everything.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task MaxLength_StopsTypingAtTheLimitOnATextElement()
    {
        const int Limit = 2;
        const int Signals = 4;
        var field = new TextField { MaxLength = Limit };
        var signalled = new List<string>();
        using var watch = field.TextChanged.SubscribeSafe(signalled.Add);

        ElementTextInput.Insert(field, RuneOf('a'));
        ElementTextInput.Insert(field, RuneOf(0x1F600));
        ElementTextInput.Insert(field, RuneOf('b'));
        var full = field.Text;
        ElementTextInput.Paste(field, "xyz");
        var pasted = field.Text;
        field.Select(0, 1);
        ElementTextInput.Paste(field, "qrs");
        var swapped = field.Text;
        field.MaxLength = 0;
        ElementTextInput.Paste(field, "tuv");

        await Assert.That(full).IsEqualTo($"a{Smile}");
        await Assert.That(pasted).IsEqualTo($"a{Smile}");
        await Assert.That(swapped).IsEqualTo($"q{Smile}");
        await Assert.That(field.Text).IsEqualTo($"qtuv{Smile}");
        await Assert.That(signalled.Count).IsEqualTo(Signals);
    }

    /// <summary>Verifies a combining sequence counts once and a limit set later cuts the text at a text element.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task MaxLength_CountsACombiningSequenceOnce()
    {
        const int Limit = 2;
        const int Below = -5;
        var field = new TextField { Text = $"{AccentedE}{AccentedE}z" };

        field.MaxLength = Limit;
        var cut = field.Text;
        field.MaxLength = AtRunTime.Value(Below);
        field.Text = "0123456789";

        await Assert.That(cut).IsEqualTo($"{AccentedE}{AccentedE}");
        await Assert.That(field.MaxLength).IsEqualTo(0);
        await Assert.That(field.Text).IsEqualTo("0123456789");
    }

    /// <summary>Verifies letters take the case asked for as they are typed and when text is set from code.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Casing_GivesLettersTheirCase()
    {
        var field = new TextField { Casing = TextCasing.Upper, Text = "abc" };
        ElementTextInput.Insert(field, RuneOf('d'));
        ElementTextInput.Paste(field, "efg");
        var upper = field.Text;
        field.Casing = TextCasing.Lower;
        var lower = field.Text;
        field.Casing = TextCasing.None;
        ElementTextInput.Insert(field, RuneOf('Q'));

        await Assert.That(upper).IsEqualTo("ABCDEFG");
        await Assert.That(lower).IsEqualTo("abcdefg");
        await Assert.That(field.Text).IsEqualTo("abcdefgQ");
        await Assert.That(field.Casing).IsEqualTo(TextCasing.None);
    }

    /// <summary>Verifies characters outside the set or the list are left out of typing, pasting and text set from code, and that line breaks stay in a field of several lines.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task AllowedCharacters_LeaveOutWhatIsNotAllowed()
    {
        var field = new TextField { CharacterSet = TextCharacterSet.Digits, AllowedCharacters = "0-5" };
        ElementTextInput.Insert(field, RuneOf('x'));
        ElementTextInput.Insert(field, RuneOf('7'));
        ElementTextInput.Insert(field, RuneOf('4'));
        ElementTextInput.Paste(field, "1a2b9 3");
        var typed = field.Text;
        field.Text = Descending;
        var set = field.Text;
        field.AllowedCharacters = string.Empty;
        field.Text = Descending;
        var widened = field.Text;
        var lines = new TextField { Kind = TextFieldKind.MultiLine, CharacterSet = TextCharacterSet.Digits, Text = "1\nx2" };
        field.AllowedCharacters = null!;

        await Assert.That(typed).IsEqualTo("4123");
        await Assert.That(set).IsEqualTo("5");
        await Assert.That(widened).IsEqualTo(Descending);
        await Assert.That(lines.Text).IsEqualTo("1\n2");
        await Assert.That(field.AllowedCharacters).IsEqualTo(string.Empty);
    }

    /// <summary>Verifies edits from code go through the same rules as typing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Edit_FromCode_GoesThroughTheRules()
    {
        const int Limit = 4;
        var field = new TextField { CharacterSet = TextCharacterSet.Digits, MaxLength = Limit };

        field.Edit("12ab3456", int.MaxValue);

        await Assert.That(field.Text).IsEqualTo("1234");
        await Assert.That(field.Caret).IsEqualTo(Limit);
    }

    /// <summary>Verifies a character must pass the mask and the rules, and the case is applied to a place of the mask.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Mask_WithRules_TakesOnlyWhatBothAllow()
    {
        var field = new TextField { Mask = "AAAA", CharacterSet = TextCharacterSet.Letters, Casing = TextCasing.Upper, MaxLength = 1 };
        field.MoveCaret(0);

        ElementTextInput.Insert(field, RuneOf('1'));
        ElementTextInput.Insert(field, RuneOf('a'));
        ElementTextInput.Insert(field, RuneOf('b'));
        ElementTextInput.Paste(field, "c9d");
        var filled = field.Text;
        var limit = field.Rules.MaxLength;
        var surrogate = new TextField { Mask = "&&", CharacterSet = TextCharacterSet.Any, Casing = TextCasing.Lower, Text = "😀" };

        await Assert.That(filled).IsEqualTo("ABCD");
        await Assert.That(limit).IsEqualTo(0);
        await Assert.That(surrogate.Text).IsEqualTo("__");
    }

    /// <summary>Verifies a place that does not take a character leaves it out even when the rules would allow it, and a replacement into a mask lands in its places.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Mask_WithRules_LeavesOutWhatThePlaceRefuses()
    {
        var field = new TextField { Mask = "000", Casing = TextCasing.Upper, Text = "a1b2" };
        var initial = field.Text;
        field.EditHandler = static (in edit) => !edit.Inserted.IsEmpty ? TextEditVerdict.Replace("98") : TextEditVerdict.Accept;
        field.MoveCaret(0);

        ElementTextInput.Insert(field, RuneOf('5'));

        var digitsOnly = new TextField { Mask = "&&", CharacterSet = TextCharacterSet.Digits, Text = "a1" };

        await Assert.That(digitsOnly.Text).IsEqualTo("1_");
        await Assert.That(initial).IsEqualTo("12_");
        await Assert.That(field.Text).IsEqualTo("982");
    }

    /// <summary>Verifies an edit that keeps the end of a surrogate pair while changing its start is shown to the handler as the whole pair.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task EditHandler_SharedLowHalf_IsNotTreatedAsCommon()
    {
        var seen = new List<string>();
        var field = new TextField { Text = "😀", EditHandler = (in edit) => Accept(seen, in edit) };

        field.Edit("🨀", int.MaxValue);

        await Assert.That(seen).IsEquivalentTo(["😀|0|2|🨀|😀"]);
    }

    /// <summary>Verifies a mask fixes the length itself while the limit is kept for later.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Mask_IgnoresTheLimitWhileItIsSet()
    {
        var field = new TextField { MaxLength = 1, Mask = "00" };

        field.Text = "12";
        var masked = field.Text;
        field.Mask = string.Empty;

        await Assert.That(masked).IsEqualTo("12");
        await Assert.That(field.Rules.MaxLength).IsEqualTo(1);
        await Assert.That(field.Text).IsEqualTo("1");
    }

    /// <summary>Verifies a handler is asked about typing, pasting, deleting and edits from code the same way, with the edit's numbers.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task EditHandler_IsAskedAboutEveryKindOfEdit()
    {
        var seen = new List<string>();
        var field = new TextField { EditHandler = (in edit) => Accept(seen, in edit) };

        ElementTextInput.Insert(field, RuneOf('a'));
        ElementTextInput.Paste(field, "bc");
        field.Select(1, 1);
        _ = ElementTextInput.Key(field, Key.Delete);
        field.Edit("ac!", int.MaxValue);
        field.Edit("ac!", 0);
        field.MoveCaret(1);
        _ = ElementTextInput.Key(field, Key.Back);

        await Assert.That(seen).IsEquivalentTo(["|0|0|a|", "a|1|0|bc|", "abc|1|1||b", "ac|2|0|!|", "ac!|0|1||a"]);
        await Assert.That(field.Text).IsEqualTo("c!");
    }

    /// <summary>Verifies a refusal leaves the text, the caret and the selection where they were and signals nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task EditHandler_Refuse_LeavesTheFieldAlone()
    {
        const int From = 1;
        const int Selected = 3;
        var field = new TextField { Text = "hello", EditHandler = static (in _) => TextEditVerdict.Refuse };
        var signalled = 0;
        using var watch = field.TextChanged.SubscribeSafe(_ => signalled++);
        field.Select(From, Selected);

        ElementTextInput.Insert(field, RuneOf('x'));
        ElementTextInput.Paste(field, "yy");
        _ = ElementTextInput.Key(field, Key.Delete);
        field.Edit("other", 0);

        await Assert.That(field.Text).IsEqualTo("hello");
        await Assert.That(field.SelectionStart).IsEqualTo(From);
        await Assert.That(field.SelectionLength).IsEqualTo(Selected);
        await Assert.That(signalled).IsEqualTo(0);
    }

    /// <summary>Verifies a replacement lands where the inserted text would have, through the mask and the rules, with the caret after what was kept.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task EditHandler_Replace_PutsTheHandlersTextInItsPlace()
    {
        const int Limit = 4;
        var field = new TextField
        {
            Text = "ab",
            CharacterSet = TextCharacterSet.Letters,
            Casing = TextCasing.Upper,
            MaxLength = Limit,
            EditHandler = static (in edit) => edit.Inserted.SequenceEqual("Z") ? TextEditVerdict.Replace("q1rstu") : TextEditVerdict.Accept,
        };
        field.MoveCaret(1);

        ElementTextInput.Insert(field, RuneOf('z'));
        var replaced = field.Text;
        var caret = field.Caret;
        field.MaxLength = 0;
        field.EditHandler = static (in _) => TextEditVerdict.Replace(null);
        field.MoveCaret(0);
        ElementTextInput.Insert(field, RuneOf('k'));

        await Assert.That(replaced).IsEqualTo("AQRS");
        await Assert.That(caret).IsEqualTo(Limit);
        await Assert.That(field.Text).IsEqualTo("AQRS");
        await Assert.That(field.Caret).IsEqualTo(0);
    }

    /// <summary>Verifies a handler is not asked when the text does not change, nor in a field that is read-only or disabled.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task EditHandler_IsNotAskedWhenNothingChanges()
    {
        var seen = new List<string>();
        var field = new TextField { Text = "ab", EditHandler = (in edit) => Accept(seen, in edit) };

        field.Edit("ab", 1);
        field.IsReadOnly = true;
        field.Edit("abc", 1);
        field.IsReadOnly = false;
        field.IsEnabled = false;
        field.Edit("abc", 1);

        await Assert.That(seen).IsEmpty();
        await Assert.That(field.Text).IsEqualTo("ab");
        await Assert.That(static () => new TextField().Commit(null!, 0)).Throws<ArgumentNullException>();
    }

    /// <summary>Verifies the edit a handler sees never cuts a surrogate pair in two.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task EditHandler_Edit_NeverSplitsASurrogatePair()
    {
        const string Second = "\U0001F601";
        const string Third = "\U0001F602";
        var seen = new List<string>();
        var field = new TextField { Text = $"{Smile}{Second}", EditHandler = (in edit) => Accept(seen, in edit) };

        field.Edit($"{Smile}{Third}", int.MaxValue);
        field.Edit($"{Third}{Smile}{Third}", int.MaxValue);

        await Assert.That(seen).IsEquivalentTo([$"{Smile}{Second}|2|2|{Third}|{Second}", $"{Smile}{Third}|0|0|{Third}|"]);
    }

    /// <summary>Verifies a text edit built from numbers that do not fit its texts gives empty spans and not an error.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TextEdit_NumbersThatDoNotFit_GiveEmptySpans()
    {
        const int PastTheEnd = 5;
        var edit = new TextEdit("ab", PastTheEnd, PastTheEnd + 1, "abc");
        var missing = default(TextEdit);
        var negative = new TextEdit("ab", -1, -1, "ab");
        var wide = new TextEdit("ab", 0, int.MaxValue, "ab");

        await Assert.That(edit.Inserted.IsEmpty).IsTrue();
        await Assert.That(edit.Removed.IsEmpty).IsTrue();
        await Assert.That(missing.Inserted.IsEmpty).IsTrue();
        await Assert.That(missing.Removed.IsEmpty).IsTrue();
        await Assert.That(negative.Inserted.IsEmpty).IsTrue();
        await Assert.That(negative.Removed.IsEmpty).IsTrue();
        await Assert.That(wide.Inserted.IsEmpty).IsTrue();
    }

    /// <summary>Verifies the verdicts say what they mean.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Verdicts_SayWhatTheyMean()
    {
        await Assert.That(TextEditVerdict.Accept.Answer).IsEqualTo(TextEditAnswer.Accept);
        await Assert.That(TextEditVerdict.Refuse.Answer).IsEqualTo(TextEditAnswer.Refuse);
        await Assert.That(TextEditVerdict.Replace("x")).IsEqualTo(new(TextEditAnswer.Replace, "x"));
    }

    /// <summary>Verifies the field's rules are what the properties say, and none are active by default.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Rules_FollowTheFieldsProperties()
    {
        const int Limit = 3;
        var field = new TextField();
        var none = field.Rules.IsActive;
        field.MaxLength = Limit;
        field.Casing = TextCasing.Lower;
        field.CharacterSet = TextCharacterSet.Hexadecimal;
        field.AllowedCharacters = "a-f";

        await Assert.That(none).IsFalse();
        await Assert.That(field.Rules.MaxLength).IsEqualTo(Limit);
        await Assert.That(field.Rules.Casing).IsEqualTo(TextCasing.Lower);
        await Assert.That(field.Rules.Set).IsEqualTo(TextCharacterSet.Hexadecimal);
        await Assert.That(field.Rules.Allowed!.Contains('c')).IsTrue();
        await Assert.That(new TextRules(0, TextCasing.None, TextCharacterSet.Any, null).IsActive).IsFalse();
        await Assert.That(new TextRules(0, TextCasing.Upper, TextCharacterSet.Any, null).IsActive).IsTrue();
        await Assert.That(new TextRules(0, TextCasing.None, TextCharacterSet.Digits, null).IsActive).IsTrue();
        await Assert.That(new TextRules(0, TextCasing.None, TextCharacterSet.Any, CharacterRanges.Parse("a")).IsActive).IsTrue();
    }

    /// <summary>Verifies setting a property to the value it has changes nothing, and a rule set later reshapes the caret and the selection.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Rules_SetLater_KeepTheCaretInsideTheText()
    {
        const string Whole = "123456";
        const int Limit = 2;
        var field = new TextField { Text = Whole };
        field.Select(1, Whole.Length - 1);

        field.MaxLength = 0;
        field.Casing = TextCasing.None;
        field.CharacterSet = TextCharacterSet.Any;
        field.AllowedCharacters = string.Empty;
        var same = field.Text;
        field.MaxLength = Limit;

        await Assert.That(same).IsEqualTo(Whole);
        await Assert.That(field.Text).IsEqualTo("12");
        await Assert.That(field.Caret).IsEqualTo(Limit);
        await Assert.That(field.SelectionStart + field.SelectionLength).IsEqualTo(Limit);
    }

    /// <summary>Verifies a password field still never copies or cuts, with rules set.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Password_WithRules_NeverCopies()
    {
        const string Secret = "1234";
        var field = new TextField { Kind = TextFieldKind.Password, MaxLength = Secret.Length, CharacterSet = TextCharacterSet.Digits, Text = Secret };
        var clipboard = new MemoryClipboard();
        field.Select(0, Secret.Length);

        _ = ElementTextInput.Key(field, Key.C, KeyModifiers.Control, clipboard, default);
        _ = ElementTextInput.Key(field, Key.X, KeyModifiers.Control, clipboard, default);

        await Assert.That(clipboard.Text).IsNullOrEmpty();
        await Assert.That(field.Text).IsEqualTo(Secret);
    }

    /// <summary>Verifies the plain words for each cause, and that the host's own words win.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Refusals_MessageFor_ChoosesPlainWordsOrTheHosts()
    {
        var field = new TextField();
        var sets = Enum.GetValues<TextCharacterSet>();
        var words = new List<string>();
        foreach (var set in sets)
        {
            field.CharacterSet = set;
            words.Add(TextRefusals.MessageFor(field, TextRefusal.Character));
        }

        var length = TextRefusals.MessageFor(field, TextRefusal.Length);
        var handler = TextRefusals.MessageFor(field, TextRefusal.Handler);
        field.RefusalMessage = "Nur Ziffern";

        await Assert.That(words[1]).IsEqualTo("Only digits are allowed.");
        await Assert.That(words.Distinct().Count()).IsEqualTo(sets.Length);
        await Assert.That(length).IsEqualTo("The text is at its longest.");
        await Assert.That(handler).IsEqualTo("That change is not allowed.");
        await Assert.That(TextRefusals.MessageFor(field, TextRefusal.Character)).IsEqualTo("Nur Ziffern");
        await Assert.That(static () => TextRefusals.MessageFor(null!, TextRefusal.Length)).Throws<ArgumentNullException>();
    }

    /// <summary>Verifies the shaped insert hands out a pooled buffer for a long paste and rejects missing rules.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ShapedInsert_LongText_UsesAPooledBuffer()
    {
        const int length = StackSize + StackSize;
        var shaped = ShapeLong(length);

        await Assert.That(shaped.Count).IsEqualTo(length);
        await Assert.That(shaped.Last).IsEqualTo('A');
        await Assert.That(shaped.Refusal).IsEqualTo(TextRefusal.None);
        await Assert.That(static () => TextInputRules.Shape(null!, "a", false)).Throws<ArgumentNullException>();
        await Assert.That(static () => TextInputRules.Room(null!, "a", 0, 0, 0)).Throws<ArgumentNullException>();
        await Assert.That(static () => TextMasks.Apply([], "a", null!)).Throws<ArgumentNullException>();
        await Assert.That(ShapedInsert.StackLength).IsEqualTo(StackSize);
    }

    /// <summary>Gets whether a character is in a named set.</summary>
    /// <param name="set">The set.</param>
    /// <param name="character">The character.</param>
    /// <returns><see langword="true"/> when it is.</returns>
    private static bool Passes(TextCharacterSet set, char character) => TextInputRules.Allows(set, RuneOf(character));

    /// <summary>Makes a character from a code point.</summary>
    /// <param name="codePoint">The code point.</param>
    /// <returns>The character.</returns>
    private static Rune RuneOf(int codePoint) => new(codePoint);

    /// <summary>Notes an edit and lets it land.</summary>
    /// <param name="seen">The notes.</param>
    /// <param name="edit">The edit.</param>
    /// <returns>The answer that lets it land.</returns>
    private static TextEditVerdict Accept(List<string> seen, in TextEdit edit)
    {
        seen.Add($"{edit.Before}|{edit.Start}|{edit.Length}|{edit.Inserted}|{edit.Removed}");
        return TextEditVerdict.Accept;
    }

    /// <summary>Shapes a long text of the letter a into capitals through a shaped insert.</summary>
    /// <param name="length">The text's length.</param>
    /// <returns>What came out.</returns>
    private static LongShape ShapeLong(int length)
    {
        var rules = new TextRules(0, TextCasing.Upper, TextCharacterSet.Any, null);
        using var shaped = ShapedInsert.Of(rules, new string('a', length), false, int.MaxValue, new char[StackSize]);
        return new(shaped.Text.Length, shaped.Text[^1], shaped.Refusal);
    }

    /// <summary>What a long text came to once it was shaped.</summary>
    /// <param name="Count">The characters kept.</param>
    /// <param name="Last">The last character kept.</param>
    /// <param name="Refusal">What was kept out.</param>
    private readonly record struct LongShape(int Count, char Last, TextRefusal Refusal);
}
