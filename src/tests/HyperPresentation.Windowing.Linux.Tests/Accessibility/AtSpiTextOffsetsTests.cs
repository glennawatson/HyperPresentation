// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Text;
using CsCheck;
using HyperPresentation.Core.Accessibility;
using HyperPresentation.Platform.Linux.Accessibility.AtSpi;
using HyperPresentation.Platform.Linux.DBus;
using static HyperPresentation.Windowing.Tests.Accessibility.AtSpiReplies;

namespace HyperPresentation.Windowing.Tests.Accessibility;

/// <summary>Checks that AT-SPI offsets count Unicode characters, as its <c>Text</c> interface says, and not UTF-16 code units.</summary>
public sealed class AtSpiTextOffsetsTests
{
    /// <summary>A character that takes two UTF-16 code units.</summary>
    private const int Astral = 0x1F600;

    /// <summary>A text whose second character takes two code units.</summary>
    private const string Text = "a\U0001F600bc";

    /// <summary>The number of characters in the text.</summary>
    private const int Characters = 4;

    /// <summary>The offset of the <c>b</c> in characters.</summary>
    private const int LetterOffset = 2;

    /// <summary>The offset of the <c>b</c> in code units.</summary>
    private const int LetterIndex = 3;

    /// <summary>Verifies that a character offset converts to the index its character starts at, and back.</summary>
    [Test]
    public void Offsets_AnyText_MatchTheCharactersOfTheText() =>
        Gen.OneOf(Gen.Const("a"), Gen.Const("é"), Gen.Const("\U0001F600")).Array[0, 16].Sample(static parts =>
        {
            var value = string.Concat(parts);
            var index = 0;
            for (var offset = 0; offset < parts.Length; offset++)
            {
                if (AtSpiTextOffsets.ToIndex(value, offset) != index || AtSpiTextOffsets.ToOffset(value, index) != offset)
                {
                    return false;
                }

                index += parts[offset].Length;
            }

            return AtSpiTextOffsets.Count(value) == parts.Length && AtSpiTextOffsets.ToIndex(value, parts.Length) == value.Length;
        });

    /// <summary>Verifies that an offset before the text stays as it is and one past the end stays as far past it.</summary>
    [Test]
    public void Offsets_OutsideTheText_KeepTheirDistance() =>
        Gen.Select(Gen.String, Gen.Int[1, 1000]).Sample(static (value, distance) =>
            AtSpiTextOffsets.ToIndex(value, -distance) == -distance
            && AtSpiTextOffsets.ToOffset(value, -distance) == -distance
            && AtSpiTextOffsets.ToIndex(value, AtSpiTextOffsets.Count(value) + distance) == value.Length + distance
            && AtSpiTextOffsets.ToOffset(value, value.Length + distance) == AtSpiTextOffsets.Count(value) + distance);

    /// <summary>Verifies that the largest offset does not wrap around.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ToIndex_LargestOffset_DoesNotWrap() => await Assert.That(AtSpiTextOffsets.ToIndex(Text, int.MaxValue)).IsEqualTo(int.MaxValue);

    /// <summary>Verifies the text interface counts, reads and moves by characters.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TextInterface_CountsCharactersNotCodeUnits()
    {
        var tree = new ScriptedAccessibleTree();
        var edit = tree.Get(ScriptedAccessibleTree.EditId)!;
        tree.Put(edit with { Text = new(Text, LetterIndex, 1, LetterIndex) });
        await using var harness = await AtSpiHandlerHarness.StartAsync(tree);

        var count = await harness.GetIntPropertyAsync(ScriptedAccessibleTree.EditPath, AtSpiNames.TextInterface, "CharacterCount");
        var caret = await harness.GetIntPropertyAsync(ScriptedAccessibleTree.EditPath, AtSpiNames.TextInterface, "CaretOffset");
        var range = await CallEditAsync(harness, "GetText", "ii", static (ref DBusMessageWriter writer) => Write(ref writer, 1, LetterOffset), ReadString);
        var character = await CallEditAsync(harness, "GetCharacterAtOffset", "i", static (ref DBusMessageWriter writer) => writer.WriteInt32(1), ReadInt);
        _ = await CallEditAsync(harness, "SetCaretOffset", "i", static (ref DBusMessageWriter writer) => writer.WriteInt32(LetterOffset), ReadBool);

        await Assert.That(count).IsEqualTo(Characters);
        await Assert.That(caret).IsEqualTo(LetterOffset);
        await Assert.That(range).IsEqualTo(char.ConvertFromUtf32(Astral));
        await Assert.That(character).IsEqualTo(Astral);
        await Assert.That(tree.LastCaret).IsEqualTo(LetterIndex);
        await Assert.That(Encoding.UTF8.GetByteCount(range)).IsEqualTo(Characters);
    }

    /// <summary>Verifies that half a surrogate pair on its own is answered with its code unit.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task CharacterAtOffset_LoneSurrogate_GivesTheCodeUnit()
    {
        const char half = '\uD800';
        var tree = new ScriptedAccessibleTree();
        var edit = tree.Get(ScriptedAccessibleTree.EditId)!;
        tree.Put(edit with { Text = new(new string(half, 1), 0, 0, 0) });
        await using var harness = await AtSpiHandlerHarness.StartAsync(tree);

        var character = await CallEditAsync(harness, "GetCharacterAtOffset", "i", static (ref DBusMessageWriter writer) => writer.WriteInt32(0), ReadInt);

        await Assert.That(character).IsEqualTo((int)half);
    }

    /// <summary>Verifies that the text boxes come back as four numbers, as <c>Text.xml</c> declares and clients require.</summary>
    /// <param name="member">The method.</param>
    /// <param name="signature">The signature of its arguments.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("GetCharacterExtents", "iu")]
    [Arguments("GetRangeExtents", "iiu")]
    public async Task TextExtents_ReplyWithFourNumbers(string member, string signature)
    {
        await using var harness = await AtSpiHandlerHarness.StartAsync(new());

        var replied = await CallEditAsync(
            harness,
            member,
            signature,
            (ref DBusMessageWriter writer) =>
            {
                for (var i = 0; i < signature.Length; i++)
                {
                    writer.WriteUInt32(0);
                }
            },
            static message => message.Signature);

        await Assert.That(replied).IsEqualTo("iiii");
        await Assert.That(AtSpiIntrospection.MembersOf(AtSpiNames.TextInterface).Single(found => found.Name == member).Output).IsEqualTo("iiii");
    }

    /// <summary>Calls a text method on the text box.</summary>
    /// <typeparam name="T">The type of the result.</typeparam>
    /// <param name="harness">The harness.</param>
    /// <param name="member">The method.</param>
    /// <param name="signature">The signature of the arguments.</param>
    /// <param name="arguments">Writes the arguments.</param>
    /// <param name="reader">Reads the result.</param>
    /// <returns>The result.</returns>
    private static Task<T> CallEditAsync<T>(AtSpiHandlerHarness harness, string member, string signature, WriteCallArguments arguments, Func<DBusMessage, T> reader) =>
        harness.CallAsync(ScriptedAccessibleTree.EditPath, AtSpiNames.TextInterface, member, signature, arguments, reader);

    /// <summary>Writes two numbers.</summary>
    /// <param name="writer">The writer.</param>
    /// <param name="first">The first.</param>
    /// <param name="second">The second.</param>
    private static void Write(ref DBusMessageWriter writer, int first, int second)
    {
        writer.WriteInt32(first);
        writer.WriteInt32(second);
    }
}
