// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Text;
using BenchmarkDotNet.Attributes;
using HyperPresentation.Controls.Elements;

namespace HyperPresentation.Benchmarks;

/// <summary>
/// Measures typing one character into a text field with no rules, with a limit, a case and allowed characters, and through an edit
/// handler, a key the rules refuse, and a long paste put through the rules into a buffer.
/// </summary>
public class TextInputRulesBenchmarks
{
    /// <summary>The most text elements the limited field holds.</summary>
    private const int Limit = 32;

    /// <summary>The characters of the pasted text.</summary>
    private const int PasteLength = 2_000;

    /// <summary>The letter asked about.</summary>
    private readonly Rune _letter = new('Q');

    /// <summary>A field with no rules.</summary>
    private TextField _plain = null!;

    /// <summary>A field with a limit, a case and allowed characters, that takes the typed letter.</summary>
    private TextField _ruled = null!;

    /// <summary>A field that takes digits only, which the typed letter is not.</summary>
    private TextField _digits = null!;

    /// <summary>A field with a limit alone.</summary>
    private TextField _limited = null!;

    /// <summary>A field with a case alone.</summary>
    private TextField _cased = null!;

    /// <summary>A field with a named set alone.</summary>
    private TextField _named = null!;

    /// <summary>A field with a list of allowed characters alone.</summary>
    private TextField _listed = null!;

    /// <summary>A field with a handler that accepts every edit.</summary>
    private TextField _handled = null!;

    /// <summary>The rules a long paste goes through.</summary>
    private TextRules _rules = null!;

    /// <summary>The pasted text.</summary>
    private string _paste = string.Empty;

    /// <summary>Where the pasted text is put.</summary>
    private char[] _buffer = [];

    /// <summary>Builds the fields, the rules and the text.</summary>
    [GlobalSetup]
    public void Setup()
    {
        _plain = new();
        _ruled = new() { MaxLength = Limit, Casing = TextCasing.Upper, CharacterSet = TextCharacterSet.Letters, AllowedCharacters = "A-Z" };
        _digits = new() { CharacterSet = TextCharacterSet.Digits };
        _handled = new() { EditHandler = static (in _) => TextEditVerdict.Accept };
        _limited = new() { MaxLength = Limit };
        _cased = new() { Casing = TextCasing.Upper };
        _named = new() { CharacterSet = TextCharacterSet.Letters };
        _listed = new() { AllowedCharacters = "a-z" };
        _rules = _ruled.Rules;
        _paste = new('a', PasteLength);
        _buffer = new char[PasteLength];
    }

    /// <summary>Releases the fields.</summary>
    [GlobalCleanup]
    public void Cleanup()
    {
        _plain.Dispose();
        _ruled.Dispose();
        _digits.Dispose();
        _handled.Dispose();
    }

    /// <summary>Types a letter and empties the field, with no rules.</summary>
    /// <returns>The length of the text.</returns>
    [Benchmark(Baseline = true)]
    public int TypeAndEraseWithoutRules() => TypeAndErase(_plain);

    /// <summary>Types a letter and empties the field, with a limit, a case, a named set and allowed characters.</summary>
    /// <returns>The length of the text.</returns>
    [Benchmark]
    public int TypeAndEraseWithRules() => TypeAndErase(_ruled);

    /// <summary>Types a letter and empties the field, with a limit alone.</summary>
    /// <returns>The length of the text typed.</returns>
    [Benchmark]
    public int TypeAndEraseWithLimitOnly() => TypeAndErase(_limited);

    /// <summary>Types a letter and empties the field, with a case alone.</summary>
    /// <returns>The length of the text typed.</returns>
    [Benchmark]
    public int TypeAndEraseWithCaseOnly() => TypeAndErase(_cased);

    /// <summary>Types a letter and empties the field, with a named set alone.</summary>
    /// <returns>The length of the text typed.</returns>
    [Benchmark]
    public int TypeAndEraseWithSetOnly() => TypeAndErase(_named);

    /// <summary>Types a letter and empties the field, with a list of allowed characters alone.</summary>
    /// <returns>The length of the text typed.</returns>
    [Benchmark]
    public int TypeAndEraseWithListOnly() => TypeAndErase(_listed);

    /// <summary>Types a letter and empties the field, with an edit handler that accepts.</summary>
    /// <returns>The length of the text.</returns>
    [Benchmark]
    public int TypeAndEraseWithHandler() => TypeAndErase(_handled);

    /// <summary>Types a letter a digits-only field refuses.</summary>
    /// <returns>The length of the text.</returns>
    [Benchmark]
    public int TypeRefusedLetter()
    {
        ElementTextInput.Insert(_digits, new('x'));
        return _digits.Text.Length;
    }

    /// <summary>Puts a long text through the rules into a buffer.</summary>
    /// <returns>The characters kept.</returns>
    [Benchmark]
    public int ShapeLongPaste() => TextInputRules.Shape(_rules, _paste, _buffer, false, Limit, out _);

    /// <summary>Puts one typed letter through the rules into a buffer.</summary>
    /// <returns>The characters kept.</returns>
    [Benchmark]
    public int ShapeTypedLetter() => TextInputRules.Shape(_rules, "a", _buffer, false, Limit, out _);

    /// <summary>Works out the room a typed letter has before the limit.</summary>
    /// <returns>The room.</returns>
    [Benchmark]
    public int RoomForTypedLetter() => TextInputRules.Room(_rules, _ruled.Text, 0, 0, 1);

    /// <summary>Counts the text elements of a long text.</summary>
    /// <returns>The count.</returns>
    [Benchmark]
    public int CountElements() => TextInputRules.Elements(_paste);

    /// <summary>Asks whether a letter is allowed.</summary>
    /// <returns><see langword="true"/> when it is.</returns>
    [Benchmark]
    public bool AllowsLetter() => TextInputRules.Allows(_rules, _letter);

    /// <summary>Types a letter and empties the field from code.</summary>
    /// <param name="field">The field.</param>
    /// <returns>The length of the text typed.</returns>
    private static int TypeAndErase(TextField field)
    {
        ElementTextInput.Insert(field, new('a'));
        var typed = field.Text.Length;
        field.Text = string.Empty;
        return typed;
    }
}
