// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Core.Accessibility;
using HyperPresentation.Platform.Linux.Accessibility.AtSpi;
using HyperPresentation.Platform.Linux.DBus;
using static HyperPresentation.Windowing.Tests.Accessibility.AtSpiReplies;

namespace HyperPresentation.Windowing.Tests.Accessibility;

/// <summary>Calls the <c>org.a11y.atspi.Text</c>, document and application interfaces over a private bus, the way a screen reader does.</summary>
public sealed class AtSpiTextMethodsTests
{
    /// <summary>The method that gets one selection.</summary>
    private const string GetSelectionMethod = "GetSelection";

    /// <summary>The method that gets a stretch around an offset by boundary.</summary>
    private const string TextAtOffsetMethod = "GetTextAtOffset";

    /// <summary>The method that gets the number of selections.</summary>
    private const string SelectionCountMethod = "GetNSelections";

    /// <summary>The method that gets the attributes at an offset.</summary>
    private const string AttributesMethod = "GetAttributes";

    /// <summary>The signature of a stretch request: an offset and a number.</summary>
    private const string OffsetAndNumberSignature = "iu";

    /// <summary>The signature of an offset.</summary>
    private const string OffsetSignature = "i";

    /// <summary>The signature of two offsets.</summary>
    private const string TwoOffsetsSignature = "ii";

    /// <summary>The signature of two offsets and a coordinate type.</summary>
    private const string RangeSignature = "iiu";

    /// <summary>The coordinate type of the whole screen.</summary>
    private const uint Screen = 0;

    /// <summary>The coordinate type of the window.</summary>
    private const uint InWindow = 1;

    /// <summary>The offset where the word "world" starts.</summary>
    private const int WorldStart = 6;

    /// <summary>The offset where the word "world" ends.</summary>
    private const int WorldEnd = 11;

    /// <summary>An offset inside the second sentence.</summary>
    private const int InsideSecondSentence = 15;

    /// <summary>An offset far past the end of the text.</summary>
    private const int PastTheEnd = 9999;

    /// <summary>An offset before the start of the text.</summary>
    private const int BeforeTheStart = -4;

    /// <summary>The offset the caret is moved to.</summary>
    private const int NewCaret = 3;

    /// <summary>The second offset of a short range.</summary>
    private const int RangeEnd = 4;

    /// <summary>The distance of the text box from the window's corner.</summary>
    private const int TextBoxInset = 10;

    /// <summary>The offset of the second letter of the text.</summary>
    private const int SecondLetterOffset = 1;

    /// <summary>The second letter of the text.</summary>
    private const int SecondLetter = 'e';

    /// <summary>Verifies the parts of the text a request can ask for.</summary>
    /// <param name="start">The first offset.</param>
    /// <param name="end">The second offset.</param>
    /// <param name="expected">The text.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(0, -1, ScriptedAccessibleTree.EditText)]
    [Arguments(WorldStart, WorldEnd, "world")]
    [Arguments(BeforeTheStart, PastTheEnd, ScriptedAccessibleTree.EditText)]
    public async Task Text_ReadsARange(int start, int end, string expected)
    {
        await using var harness = await AtSpiHandlerHarness.StartAsync(new());

        var text = await CallEditAsync(harness, "GetText", TwoOffsetsSignature, (ref DBusMessageWriter writer) => WriteTwoInts(ref writer, start, end), ReadString);

        await Assert.That(text).IsEqualTo(expected);
    }

    /// <summary>Verifies the character count and the caret, and that the caret is moved through the tree.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Text_ReportsAndMovesTheCaret()
    {
        var tree = new ScriptedAccessibleTree();
        await using var harness = await AtSpiHandlerHarness.StartAsync(tree);

        var count = await harness.GetIntPropertyAsync(ScriptedAccessibleTree.EditPath, AtSpiNames.TextInterface, "CharacterCount");
        var caret = await harness.GetIntPropertyAsync(ScriptedAccessibleTree.EditPath, AtSpiNames.TextInterface, "CaretOffset");
        var moved = await CallEditAsync(harness, "SetCaretOffset", OffsetSignature, static (ref DBusMessageWriter writer) => writer.WriteInt32(NewCaret), ReadBool);

        await Assert.That(count).IsEqualTo(ScriptedAccessibleTree.EditTextLength);
        await Assert.That(caret).IsEqualTo(ScriptedAccessibleTree.CaretOffset);
        await Assert.That(moved).IsTrue();
        await Assert.That(tree.LastCaret).IsEqualTo(NewCaret);
    }

    /// <summary>Verifies the stretch of text found around an offset by each old style boundary type.</summary>
    /// <param name="member">The method.</param>
    /// <param name="boundary">The boundary type.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(TextAtOffsetMethod, 0U)]
    [Arguments(TextAtOffsetMethod, 1U)]
    [Arguments(TextAtOffsetMethod, 2U)]
    [Arguments(TextAtOffsetMethod, 3U)]
    [Arguments(TextAtOffsetMethod, 4U)]
    [Arguments(TextAtOffsetMethod, 5U)]
    [Arguments("GetTextBeforeOffset", 1U)]
    [Arguments("GetTextBeforeOffset", 3U)]
    [Arguments("GetTextAfterOffset", 1U)]
    [Arguments("GetTextAfterOffset", 5U)]
    public async Task Text_FindsTheStretchAroundAnOffset(string member, uint boundary)
    {
        await using var harness = await AtSpiHandlerHarness.StartAsync(new());

        var stretch = await CallEditAsync(harness, member, OffsetAndNumberSignature, (ref DBusMessageWriter writer) => WriteOffsetAndUInt(ref writer, InsideSecondSentence, boundary), ReadStretch);

        await Assert.That(stretch.Start).IsGreaterThanOrEqualTo(0);
        await Assert.That(stretch.End).IsGreaterThanOrEqualTo(stretch.Start);
        await Assert.That(stretch.Text).IsEqualTo(ScriptedAccessibleTree.EditText[stretch.Start..stretch.End]);
    }

    /// <summary>Verifies the stretch of text found by each granularity.</summary>
    /// <param name="granularity">The granularity number.</param>
    /// <param name="expectedStart">Where the stretch starts at offset one.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(0U, 1)]
    [Arguments(1U, 0)]
    [Arguments(2U, 0)]
    [Arguments(3U, 0)]
    [Arguments(4U, 0)]
    public async Task Text_FindsTheStretchOfAGranularity(uint granularity, int expectedStart)
    {
        await using var harness = await AtSpiHandlerHarness.StartAsync(new());

        WriteCallArguments write = (ref DBusMessageWriter writer) => WriteOffsetAndUInt(ref writer, SecondLetterOffset, granularity);

        var stretch = await CallEditAsync(harness, "GetStringAtOffset", OffsetAndNumberSignature, write, ReadStretch);

        await Assert.That(stretch.Start).IsEqualTo(expectedStart);
        await Assert.That(stretch.Text.Length).IsGreaterThan(0);
    }

    /// <summary>Verifies the character at an offset, and zero for an offset outside the text.</summary>
    /// <param name="offset">The offset.</param>
    /// <param name="expected">The character, or zero.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(SecondLetterOffset, SecondLetter)]
    [Arguments(PastTheEnd, 0)]
    [Arguments(-1, 0)]
    public async Task Text_ReportsACharacter(int offset, int expected)
    {
        await using var harness = await AtSpiHandlerHarness.StartAsync(new());

        var character = await CallEditAsync(harness, "GetCharacterAtOffset", OffsetSignature, (ref DBusMessageWriter writer) => writer.WriteInt32(offset), ReadInt);

        await Assert.That(character).IsEqualTo(expected);
    }

    /// <summary>Verifies that the box of a character or a range is the box of the element, in the coordinates asked for.</summary>
    /// <param name="coordinateType">The coordinate type.</param>
    /// <param name="x">The expected left edge.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(Screen, ScriptedAccessibleTree.WindowX + TextBoxInset)]
    [Arguments(InWindow, TextBoxInset)]
    public async Task Text_ReportsTheBoxOfTheElement(uint coordinateType, int x)
    {
        await using var harness = await AtSpiHandlerHarness.StartAsync(new());

        var character = await CallEditAsync(harness, "GetCharacterExtents", OffsetAndNumberSignature, (ref DBusMessageWriter writer) => WriteOffsetAndUInt(ref writer, 1, coordinateType), ReadBox);
        var range = await CallEditAsync(harness, "GetRangeExtents", RangeSignature, (ref DBusMessageWriter writer) => WriteRange(ref writer, coordinateType), ReadBox);

        await Assert.That(character.X).IsEqualTo(x);
        await Assert.That(range.X).IsEqualTo(x);
        await Assert.That(range.Width).IsEqualTo(character.Width);
    }

    /// <summary>Verifies the offset found at a point, which is always the start.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Text_FindsTheOffsetAtAPoint()
    {
        await using var harness = await AtSpiHandlerHarness.StartAsync(new());

        var offset = await CallEditAsync(harness, "GetOffsetAtPoint", RangeSignature, static (ref DBusMessageWriter writer) => WritePoint(ref writer, 1, 1, InWindow), ReadInt);

        await Assert.That(offset).IsEqualTo(0);
    }

    /// <summary>Verifies the selection of the text box.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Text_ReportsTheSelection()
    {
        await using var harness = await AtSpiHandlerHarness.StartAsync(new());

        var count = await CallEditAsync(harness, SelectionCountMethod, null, null, ReadInt);
        var selection = await CallEditAsync(harness, GetSelectionMethod, OffsetSignature, static (ref DBusMessageWriter writer) => writer.WriteInt32(0), ReadTwoInts);

        await Assert.That(count).IsEqualTo(1);
        await Assert.That(selection.X).IsEqualTo(0);
        await Assert.That(selection.Y).IsEqualTo(ScriptedAccessibleTree.CaretOffset);
    }

    /// <summary>Verifies that a selection that does not exist is an error.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Text_RefusesASecondSelection()
    {
        await using var harness = await AtSpiHandlerHarness.StartAsync(new());

        await Assert.That(async () => await CallEditAsync(harness, GetSelectionMethod, OffsetSignature, static (ref DBusMessageWriter writer) => writer.WriteInt32(1), ReadTwoInts))
            .Throws<DBusErrorException>();
    }

    /// <summary>Verifies that a selection cannot be added, removed or set.</summary>
    /// <param name="member">The method.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("AddSelection")]
    [Arguments("RemoveSelection")]
    [Arguments("SetSelection")]
    public async Task Text_RefusesToChangeTheSelection(string member)
    {
        await using var harness = await AtSpiHandlerHarness.StartAsync(new());

        var done = await CallEditAsync(harness, member, null, null, ReadBool);

        await Assert.That(done).IsFalse();
    }

    /// <summary>Verifies that text with no selection reports none.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Text_WithoutASelectionReportsNone()
    {
        var tree = new ScriptedAccessibleTree();
        tree.Put(tree.Get(ScriptedAccessibleTree.EditId)! with { Text = AccessibleText.Plain("abc") });
        await using var harness = await AtSpiHandlerHarness.StartAsync(tree);

        var count = await CallEditAsync(harness, SelectionCountMethod, null, null, ReadInt);

        await Assert.That(count).IsEqualTo(0);
        await Assert.That(async () => await CallEditAsync(harness, GetSelectionMethod, OffsetSignature, static (ref DBusMessageWriter writer) => writer.WriteInt32(0), ReadTwoInts))
            .Throws<DBusErrorException>();
    }

    /// <summary>Verifies that the text has no formatting.</summary>
    /// <param name="member">The method.</param>
    /// <param name="offset">The offset.</param>
    /// <param name="expectedEnd">Where the run of formatting ends.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("GetAttributeRun", 2, ScriptedAccessibleTree.EditTextLength)]
    [Arguments(AttributesMethod, -3, ScriptedAccessibleTree.EditTextLength)]
    [Arguments(AttributesMethod, PastTheEnd, PastTheEnd)]
    public async Task Text_HasNoFormatting(string member, int offset, int expectedEnd)
    {
        await using var harness = await AtSpiHandlerHarness.StartAsync(new());

        var run = await CallEditAsync(harness, member, OffsetSignature, (ref DBusMessageWriter writer) => writer.WriteInt32(offset), ReadAttributeRun);

        await Assert.That(run.Count).IsEqualTo(0);
        await Assert.That(run.Start).IsEqualTo(0);
        await Assert.That(run.End).IsEqualTo(expectedEnd);
    }

    /// <summary>Verifies the attribute value and the default attributes, which are empty.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Text_HasNoDefaultAttributes()
    {
        await using var harness = await AtSpiHandlerHarness.StartAsync(new());

        var value = await CallEditAsync(harness, "GetAttributeValue", null, null, ReadString);
        var defaults = await CallEditAsync(harness, "GetDefaultAttributes", null, null, ReadMap);
        var defaultSet = await CallEditAsync(harness, "GetDefaultAttributeSet", null, null, ReadMap);

        await Assert.That(value).IsEqualTo(string.Empty);
        await Assert.That(defaults.Count).IsEqualTo(0);
        await Assert.That(defaultSet.Count).IsEqualTo(0);
    }

    /// <summary>Verifies the document interface of the page.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Document_AnswersEmptyValues()
    {
        await using var harness = await AtSpiHandlerHarness.StartAsync(new());

        var locale = await harness.CallAsync(ScriptedAccessibleTree.PagePath, AtSpiNames.DocumentInterface, "GetLocale", ReadString);
        var value = await harness.CallAsync(ScriptedAccessibleTree.PagePath, AtSpiNames.DocumentInterface, "GetAttributeValue", ReadString);
        var attributes = await harness.CallAsync(ScriptedAccessibleTree.PagePath, AtSpiNames.DocumentInterface, AttributesMethod, ReadMap);

        await Assert.That(locale).IsEqualTo(string.Empty);
        await Assert.That(value).IsEqualTo(string.Empty);
        await Assert.That(attributes.Count).IsEqualTo(0);
    }

    /// <summary>Verifies the application interface of the root.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Application_ReportsTheToolkit()
    {
        await using var harness = await AtSpiHandlerHarness.StartAsync(new());
        const string Application = AtSpiNames.ApplicationInterface;

        var locale = await harness.CallAsync(AtSpiNames.RootPath, Application, "GetLocale", ReadString);
        var address = await harness.CallAsync(AtSpiNames.RootPath, Application, "GetApplicationBusAddress", ReadString);
        var toolkit = await harness.GetStringPropertyAsync(AtSpiNames.RootPath, Application, "ToolkitName");
        var version = await harness.GetStringPropertyAsync(AtSpiNames.RootPath, Application, "AtspiVersion");
        var process = await harness.GetIntPropertyAsync(AtSpiNames.RootPath, Application, "Id");
        var appVersion = await harness.GetStringPropertyAsync(AtSpiNames.RootPath, Application, AtSpiNames.VersionProperty);

        await Assert.That(locale).IsEqualTo(string.Empty);
        await Assert.That(address).IsEqualTo(string.Empty);
        await Assert.That(toolkit).IsEqualTo(AtSpiNames.ToolkitName);
        await Assert.That(version).IsEqualTo(AtSpiNames.ProtocolVersion);
        await Assert.That(process).IsEqualTo(Environment.ProcessId);
        await Assert.That(appVersion.Length).IsGreaterThan(0);
    }

    /// <summary>Verifies that an assembly version is written out in full, and an assembly without one reads as 0.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task VersionText_WritesTheVersionOrZero()
    {
        await Assert.That(AtSpiApplicationMethods.VersionText(new(1, 2, 3, 4))).IsEqualTo("1.2.3.4");
        await Assert.That(AtSpiApplicationMethods.VersionText(null)).IsEqualTo("0");
    }

    /// <summary>Verifies that an element without text reads as empty text.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ValueOf_ElementWithoutText_IsEmpty()
    {
        var tree = new FakeAccessibleTree();

        await Assert.That(AtSpiTextMethods.ValueOf(tree.Get(tree.RootId)!)).IsEmpty();
    }

    /// <summary>Calls a text method on the text box.</summary>
    /// <typeparam name="T">The type of the result.</typeparam>
    /// <param name="harness">The harness.</param>
    /// <param name="member">The method.</param>
    /// <param name="signature">The signature of the arguments, or <see langword="null"/>.</param>
    /// <param name="arguments">Writes the arguments, or <see langword="null"/>.</param>
    /// <param name="reader">Reads the result.</param>
    /// <returns>The result.</returns>
    private static Task<T> CallEditAsync<T>(AtSpiHandlerHarness harness, string member, string? signature, WriteCallArguments? arguments, Func<DBusMessage, T> reader) =>
        harness.CallAsync(ScriptedAccessibleTree.EditPath, AtSpiNames.TextInterface, member, signature, arguments, reader);

    /// <summary>Writes a short range and a coordinate type.</summary>
    /// <param name="writer">The writer.</param>
    /// <param name="coordinateType">The coordinate type.</param>
    private static void WriteRange(ref DBusMessageWriter writer, uint coordinateType)
    {
        WriteTwoInts(ref writer, 0, RangeEnd);
        writer.WriteUInt32(coordinateType);
    }
}
