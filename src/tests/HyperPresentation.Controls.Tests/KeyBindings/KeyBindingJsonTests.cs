// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers;
using System.Collections.Immutable;
using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.KeyBindings;
using HyperPresentation.Testing;
using static HyperPresentation.Controls.Tests.KeyBindings.KeyBindingTestKit;

namespace HyperPresentation.Controls.Tests.KeyBindings;

/// <summary>Checks <c>.key.json</c> files read and write as UTF-8 without loss, and bad files are explained.</summary>
public sealed class KeyBindingJsonTests
{
    /// <summary>The most entries a generated file holds.</summary>
    private const int MostEntries = 6;

    /// <summary>The most chords a generated entry holds.</summary>
    private const int MostChords = 4;

    /// <summary>The longest generated text.</summary>
    private const int LongestText = 12;

    /// <summary>How often a generated optional part is missing, as a fraction.</summary>
    private const double OftenMissing = 0.5;

    /// <summary>The line the second entry of the two problem file starts on.</summary>
    private const int Two = 2;

    /// <summary>The chord the file tests give a control command.</summary>
    private const string CtrlK = "Ctrl+K";

    /// <summary>The line the bad entry of the lenient file is on, and the others.</summary>
    private static readonly int[] LenientLines = [2, 4, 5];

    /// <summary>The characters entries are written with, which need escaping in JSON.</summary>
    private static readonly Gen<string> Text = Gen.String[Gen.Char[char.MinValue, char.MaxValue].Where(static c => !char.IsSurrogate(c)), 1, LongestText];

    /// <summary>Gets a generator of chord lists, or none when the entry leaves them unchanged.</summary>
    private static Gen<ImmutableArray<KeyChord>?> ChordLists { get; } = Gen.Select(
        ChordsWithAKey.Array[0, MostChords],
        Gen.Bool,
        static (chords, absent) => absent ? null : (ImmutableArray<KeyChord>?)[.. chords]);

    /// <summary>Gets a generator of an optional text.</summary>
    private static Gen<string?> OptionalText { get; } = Gen.Select(Text, Gen.Double.Unit, static (text, chance) => chance < OftenMissing ? null : text);

    /// <summary>Gets a generator of entries, with every optional part present or missing, and text that needs escaping.</summary>
    private static Gen<KeyBindingEntry> Entries { get; } = Gen.Select(
        Text,
        ChordLists,
        OptionalText,
        OptionalText,
        OptionalText,
        OptionalText,
        static (action, chords, label, category, description, scope) => new KeyBindingEntry(action, chords, label, category, description, scope));

    /// <summary>Verifies any file written reads back equal, as bytes, as a stream and through a buffer writer.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Write_ThenRead_GivesTheSameFile()
    {
        Entries.Array[0, MostEntries].Sample(
            static entries =>
            {
                var file = KeyBindingFile.Create([.. entries]);
                var buffer = new ArrayBufferWriter<byte>();
                KeyBindingJson.Write(file, buffer);
                var read = KeyBindingJson.Read(buffer.WrittenSpan);
                return read.Version == file.Version && Same(read.Entries, file.Entries);
            },
            iter: FuzzCounts.CostlyIterations);

        await using var stream = new MemoryStream();
        var one = KeyBindingFile.Create([KeyBindingEntry.ForChords("a.b", [Chord("F5")])]);
        await KeyBindingJson.WriteAsync(one, stream, CancellationToken.None);
        stream.Position = 0;
        var read = await KeyBindingJson.ReadAsync(stream, CancellationToken.None);
        stream.Position = 0;
        var lenient = await KeyBindingJson.ReadLenientAsync(stream, CancellationToken.None);

        await Assert.That(Same(read.Entries, one.Entries)).IsTrue();
        await Assert.That(lenient.Errors.IsEmpty).IsTrue();
        await Assert.That(System.Text.Encoding.UTF8.GetString(stream.ToArray())).Contains("\"F5\"");
    }

    /// <summary>Verifies damaged bytes never throw from the try and lenient readers, and a file that reads is valid.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task DamagedBytes_NeverThrow()
    {
        byte[] good = [.. """{ "version": 1, "bindings": [ { "action": "a", "chords": ["Ctrl+S"], "x": [1, { "y": null }] } ] }"""u8];
        Gen.Select(Gen.Int[0, good.Length - 1], Gen.Byte, Gen.Bool).Sample(
            (at, value, cut) =>
            {
                var damaged = (byte[])good.Clone();
                damaged[at] = value;
                ReadOnlySpan<byte> bytes = cut ? damaged.AsSpan(0, at) : damaged;
                var ok = KeyBindingJson.TryRead(bytes, out var file, out var error);
                var lenient = KeyBindingJson.ReadLenient(bytes);
                return ok ? file is not null && lenient.Errors.IsEmpty : error is not null && error.ToString().Length > 0;
            },
            iter: FuzzCounts.Iterations);
        Gen.Byte.Array.Sample(static bytes => KeyBindingJson.ReadLenient(bytes).File is not null, iter: FuzzCounts.Iterations);

        await Assert.That(KeyBindingJson.TryRead(good, out _, out _)).IsTrue();
    }

    /// <summary>Verifies unknown fields, comments and trailing commas are skipped.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task UnknownFields_CommentsAndTrailingCommas_AreSkipped()
    {
        var text = """
            // A person's file.
            { "version": 1, "future": { "a": [1, 2, 3] }, "bindings": [
              { "action": "a.b", "chords": ["ctrl+s", "Ctrl+O",], "label": null, "extra": [ {} ], "scope": "app", "description": "d", "category": "c", },
            ], }
            """u8;

        var file = KeyBindingJson.Read(text);

        await Assert.That(file.Entries.Length).IsEqualTo(1);
        await Assert.That(string.Join(',', file.Entries[0].Chords!.Value.Select(KeyChordText.Write))).IsEqualTo("Ctrl+S,Ctrl+O");
        await Assert.That(file.Entries[0].Label).IsNull();
        await Assert.That(file.Entries[0].Scope).IsEqualTo("app");
    }

    /// <summary>Verifies each kind of mistake is explained with its line, and the action when it is in an entry.</summary>
    /// <param name="text">The file.</param>
    /// <param name="line">The line of the mistake.</param>
    /// <param name="action">The action named, or empty.</param>
    /// <param name="contains">Words the explanation holds.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("{ \"version\": 1, \"bindings\": [\n{ \"action\": \"a.b\", \"chords\": [\"Ctrl+Nope\"] } ] }", 2, "a.b", "Nope")]
    [Arguments("{ \"version\": 1, \"bindings\": [\n{ \"action\": \"a.b\", \"chords\": [3] } ] }", 2, "a.b", "key chord")]
    [Arguments("{ \"version\": 1, \"bindings\": [\n{ \"action\": \"a.b\", \"chords\": \"Ctrl+S\" } ] }", 2, "a.b", "list")]
    [Arguments("{ \"version\": 1, \"bindings\": [\n{ \"action\": \"a.b\", \"label\": 5 } ] }", 2, "a.b", "text")]
    [Arguments("{ \"version\": 1, \"bindings\": [\n{ \"chords\": [] } ] }", 2, "", "action")]
    [Arguments("{ \"version\": 1, \"bindings\": [\n5 ] }", 2, "", "object")]
    [Arguments("{ \"version\": 1, \"bindings\":\n5 }", 2, "", "list")]
    [Arguments("{ \"version\": 2,\n \"bindings\": [] }", 1, "", "version 2")]
    [Arguments("{ \"version\": \"one\",\n \"bindings\": [] }", 1, "", "whole number")]
    [Arguments("{ \"bindings\": [] }", 1, "", "no \"version\"")]
    [Arguments("[1]", 1, "", "one JSON object")]
    [Arguments("{ \"version\": 1,\n \"bindings\": [ } ", 2, "", "valid JSON")]
    public async Task Mistakes_AreExplainedWithLineAndAction(string text, int line, string action, string contains)
    {
        var bytes = System.Text.Encoding.UTF8.GetBytes(text);
        var ok = KeyBindingJson.TryRead(bytes, out _, out var error);
        KeyBindingFormatException? thrown = null;
        try
        {
            _ = KeyBindingJson.Read(bytes);
        }
        catch (KeyBindingFormatException exception)
        {
            thrown = exception;
        }

        await Assert.That(ok).IsFalse();
        await Assert.That(error!.Line).IsEqualTo(line);
        await Assert.That(error.Action).IsEqualTo(action);
        await Assert.That(error.Message).Contains(contains);
        await Assert.That(error.ToString()).Contains($"Line {line}");
        await Assert.That(thrown?.Error).IsEqualTo(error);
    }

    /// <summary>Verifies a null list of chords means unchanged, an escaped chord that is too long is refused, and only the first problem of an entry is reported.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task OddEntries_AreReadOrExplained()
    {
        var nulls = """{ "version": 1, "bindings": [ { "action": "a", "chords": null } ] }"""u8;
        var longName = new string('x', KeyChordText.MaxLength + 1);
        var escaped = System.Text.Encoding.UTF8.GetBytes($"{{ \"version\": 1, \"bindings\": [ {{ \"action\": \"a\", \"chords\": [\"Ctrl\\u002B{longName}\"] }} ] }}");
        var twice = "{ \"version\": 1, \"bindings\": [\n{ \"action\": \"a\", \"label\": 5,\n \"description\": 6 } ] }"u8;

        var read = KeyBindingJson.Read(nulls);
        var okLong = KeyBindingJson.TryRead(escaped, out _, out var longError);
        var okTwice = KeyBindingJson.TryRead(twice, out _, out var twiceError);
        var okEmpty = KeyBindingJson.TryRead(default, out _, out var emptyError);

        await Assert.That(read.Entries[0].Chords).IsNull();
        await Assert.That(okLong).IsFalse();
        await Assert.That(longError!.Message).Contains("key chord");
        await Assert.That(okTwice).IsFalse();
        await Assert.That(twiceError!.Line).IsEqualTo(Two);
        await Assert.That(okEmpty).IsFalse();
        await Assert.That(emptyError!.Message).Contains("valid JSON");
    }

    /// <summary>Verifies a lenient read keeps every good entry and reports every bad one.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Lenient_KeepsGoodEntries_AndReportsEachBadOne()
    {
        var text = """
            { "version": 1, "bindings": [
              { "action": "a", "chords": ["Nope"] },
              { "action": "b", "chords": ["Ctrl+B"] },
              { "chords": [] },
              { "action": "c", "chords": ["Ctrl+C", "Nah"] } ] }
            """u8;

        var read = KeyBindingJson.ReadLenient(text);

        await Assert.That(string.Join(',', read.File.Entries.Select(static e => e.Action))).IsEqualTo("b");
        await Assert.That(read.Errors.Select(static e => e.Line).ToArray()).IsEquivalentTo(LenientLines);
    }

    /// <summary>Verifies the exception, errors and bounds.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ExceptionsAndBounds_AreChecked()
    {
        var error = new KeyBindingError("m", 1, 1, string.Empty);

        await Assert.That(new KeyBindingFormatException(error).Error).IsSameReferenceAs(error);
        await Assert.That(new KeyBindingFormatException().Message).IsNotEmpty();
        await Assert.That(new KeyBindingFormatException("x").Error.Message).IsEqualTo("x");
        await Assert.That(new KeyBindingFormatException("x", new InvalidOperationException()).InnerException).IsNotNull();
        await Assert.That(static () => new KeyBindingFormatException((KeyBindingError)null!)).Throws<ArgumentNullException>();
        await Assert.That(error.ToString()).IsEqualTo("Line 1: m");
        await Assert.That(new KeyBindingError("m", 1, 1, "a").ToString()).Contains("\"a\"");
        await Assert.That(ReadTooBig).Throws<InvalidDataException>();
    }

    /// <summary>Verifies a file saved to disk reads back, replaces an older file whole, and a cancelled read stops.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Files_SaveAndLoad()
    {
        var folder = Directory.CreateTempSubdirectory("hp-keys-").FullName;
        try
        {
            var path = Path.Combine(folder, "user.key.json");
            var registry = new KeyBindingRegistry();
            _ = registry.Set("controls.up", [Chord(CtrlK)]);
            await registry.SaveOverridesFileAsync(path, CancellationToken.None);
            await registry.SaveOverridesFileAsync(path, CancellationToken.None);
            var other = new KeyBindingRegistry();
            var errors = await other.LoadOverridesFileAsync(path, CancellationToken.None);
            await using var stream = new MemoryStream();
            await other.SaveOverridesAsync(stream, CancellationToken.None);
            stream.Position = 0;
            var third = new KeyBindingRegistry();
            var again = await third.LoadOverridesAsync(stream, CancellationToken.None);
            stream.Position = 0;
            var fourth = new KeyBindingRegistry();
            await fourth.LoadDefaultsAsync(stream, CancellationToken.None);
            await fourth.LoadDefaultsFileAsync(path, CancellationToken.None);

            await Assert.That(errors.IsEmpty && again.IsEmpty).IsTrue();
            await Assert.That(Translated(other.Snapshot, CtrlK)).IsEqualTo("Up");
            await Assert.That(Translated(third.Snapshot, CtrlK)).IsEqualTo("Up");
            await Assert.That(Translated(fourth.Snapshot, CtrlK)).IsEqualTo("Up");
            await Assert.That(File.Exists($"{path}.tmp")).IsFalse();
            await Assert.That(CancelledRead(path)).Throws<OperationCanceledException>();
            await Assert.That(CancelledLenientRead(path)).Throws<OperationCanceledException>();
        }
        finally
        {
            Directory.Delete(folder, true);
        }
    }

    /// <summary>Reads a stream one byte over the limit.</summary>
    /// <returns>A task representing the asynchronous read.</returns>
    private static async Task ReadTooBig()
    {
        await using var big = new MemoryStream(new byte[KeyBindingJson.MaxBytes + 1]);
        _ = await KeyBindingJson.ReadAsync(big, CancellationToken.None);
    }

    /// <summary>Starts a strict file read whose token is already cancelled.</summary>
    /// <param name="path">The file.</param>
    /// <returns>A function that runs the read.</returns>
    private static Func<Task> CancelledRead(string path) => async () =>
    {
        using var cancel = new CancellationTokenSource();
        await cancel.CancelAsync();
        _ = await KeyBindingJson.ReadFileAsync(path, cancel.Token);
    };

    /// <summary>Starts a lenient file read whose token is already cancelled.</summary>
    /// <param name="path">The file.</param>
    /// <returns>A function that runs the read.</returns>
    private static Func<Task> CancelledLenientRead(string path) => async () =>
    {
        using var cancel = new CancellationTokenSource();
        await cancel.CancelAsync();
        _ = await KeyBindingJson.ReadLenientFileAsync(path, cancel.Token);
    };

    /// <summary>Compares two lists of entries part by part.</summary>
    /// <param name="left">The first list.</param>
    /// <param name="right">The second list.</param>
    /// <returns><see langword="true"/> when they are equal.</returns>
    private static bool Same(ImmutableArray<KeyBindingEntry> left, ImmutableArray<KeyBindingEntry> right)
    {
        if (left.Length != right.Length)
        {
            return false;
        }

        for (var i = 0; i < left.Length; i++)
        {
            if (!SameEntry(left[i], right[i]))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Compares two entries part by part.</summary>
    /// <param name="a">The first entry.</param>
    /// <param name="b">The second entry.</param>
    /// <returns><see langword="true"/> when they are equal.</returns>
    private static bool SameEntry(KeyBindingEntry a, KeyBindingEntry b)
    {
        var sameChords = a.Chords is { } x
            ? b.Chords is { } y && x.AsSpan().SequenceEqual(y.AsSpan())
            : b.Chords is null;
        return sameChords && a.Action == b.Action && a.Label == b.Label && a.Category == b.Category && a.Description == b.Description && a.Scope == b.Scope;
    }
}
