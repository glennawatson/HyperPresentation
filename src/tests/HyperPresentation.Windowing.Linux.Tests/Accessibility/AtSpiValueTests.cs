// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Core.Accessibility;
using HyperPresentation.Platform.Linux.Accessibility.AtSpi;
using HyperPresentation.Platform.Linux.DBus;

namespace HyperPresentation.Windowing.Tests.Accessibility;

/// <summary>Checks how values, typed text and selections reach a screen reader over a private bus.</summary>
public sealed class AtSpiValueTests
{
    /// <summary>The marker signal the tests send last.</summary>
    private const string Marker = "Announcement";

    /// <summary>The detail of words put in.</summary>
    private const string Inserted = "insert";

    /// <summary>A slider's number.</summary>
    private const double Current = 40;

    /// <summary>A slider's highest number.</summary>
    private const double Maximum = 100;

    /// <summary>The number a reader asks for.</summary>
    private const double Asked = 55;

    /// <summary>The words before a change.</summary>
    private const string Before = "Red";

    /// <summary>Verifies that a number is written through the Value interface, and refused where the element takes none.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task CurrentValue_IsWritten()
    {
        await using var harness = await AtSpiHandlerHarness.StartAsync(new());

        await SetAsync(harness, ScriptedAccessibleTree.ButtonPath);

        await Assert.That(harness.Tree.LastValue).IsEqualTo(Asked);
        await Assert.That(async () => await SetAsync(harness, ScriptedAccessibleTree.EditPath)).Throws<Exception>();
    }

    /// <summary>Verifies that a changed number is announced as the value changing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Change_OfANumberIsAValueChange()
    {
        await using var harness = await AtSpiHandlerHarness.StartAsync(new());
        var button = harness.Tree.Get(ScriptedAccessibleTree.ButtonId)!;
        var slider = button with { Value = new(string.Empty, Current, 0, Maximum, 1) };

        var signals = await ApplyAsync(harness, [new(AccessibleChangeKind.Value, slider.Id, button, slider), new(AccessibleChangeKind.Value, button.Id, button, button)]);

        await Assert.That(signals.Count).IsEqualTo(1);
        await Assert.That(signals[0].Detail).IsEqualTo("accessible-value");
    }

    /// <summary>Verifies that changed words are told as the stretch taken out and the stretch put in.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Change_OfWordsIsATextChange()
    {
        await using var harness = await AtSpiHandlerHarness.StartAsync(new());
        var button = harness.Tree.Get(ScriptedAccessibleTree.ButtonId)!;
        var red = button with { Value = AccessibleValue.Words(Before) };
        var blue = button with { Value = AccessibleValue.Words("Blue") };

        var signals = await ApplyAsync(harness, [new(AccessibleChangeKind.Value, red.Id, red, blue)]);

        await Assert.That(signals.Select(static signal => signal.Detail)).IsEquivalentTo(["delete", Inserted]);
        await Assert.That(AtSpiTextMethods.ValueOf(red)).IsEqualTo(Before);
    }

    /// <summary>Verifies that one typed character is all a reader is told.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Change_OfOneTypedCharacterTellsOnlyThatCharacter()
    {
        await using var harness = await AtSpiHandlerHarness.StartAsync(new());
        var edit = harness.Tree.Get(ScriptedAccessibleTree.EditId)!;

        var signals = await ApplyAsync(
            harness,
            [new(AccessibleChangeKind.Text, edit.Id, edit with { Text = AccessibleText.Plain("Ada") }, edit with { Text = AccessibleText.Plain("Adam") })]);

        await Assert.That(signals.Count).IsEqualTo(1);
        await Assert.That(signals[0].Detail).IsEqualTo("insert");
        await Assert.That(signals[0].Text).IsEqualTo("m");
    }

    /// <summary>Verifies that a new selection is announced along with the caret.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Change_OfTheSelectionIsAnnounced()
    {
        await using var harness = await AtSpiHandlerHarness.StartAsync(new());
        var edit = harness.Tree.Get(ScriptedAccessibleTree.EditId)!;
        var plain = edit with { Text = AccessibleText.Plain(Before) };
        var selected = edit with { Text = new(Before, 1, 0, 1) };

        var signals = await ApplyAsync(harness, [new(AccessibleChangeKind.Caret, edit.Id, plain, selected)]);

        await Assert.That(signals.Select(static signal => signal.Member))
            .IsEquivalentTo([AtSpiNames.TextCaretMovedSignal, AtSpiNames.TextSelectionChangedSignal]);
    }

    /// <summary>Verifies that the application's parent is the desktop the registry named, without which Orca speaks nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Parent_OfTheApplicationIsTheRegistrysDesktop()
    {
        await using var harness = await AtSpiHandlerHarness.StartAsync(new());
        AtSpiReference desktop = new(":1.0", AtSpiNames.RootPath);
        harness.Session.SitOn(desktop);

        var parent = await harness.CallAsync(
            AtSpiNames.RootPath,
            AtSpiNames.PropertiesInterface,
            "Get",
            "ss",
            static (ref DBusMessageWriter writer) =>
            {
                writer.WriteString(AtSpiNames.AccessibleInterface);
                writer.WriteString("Parent");
            },
            static message =>
            {
                var reader = message.GetBodyReader();
                _ = reader.ReadSignature();
                reader.AlignStruct();
                return new AtSpiReference(reader.ReadString(), reader.ReadObjectPath());
            });

        await Assert.That(parent).IsEqualTo(desktop);
    }

    /// <summary>Verifies that the character at the caret has the caret's own box, which a magnifier follows, and other text the field's.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Extents_OfTheCharacterAtTheCaretAreTheCaretsBox()
    {
        var caret = new AccessibleBounds(ScriptedAccessibleTree.WindowX, 1, 1, 1);
        var tree = new ScriptedAccessibleTree { Caret = caret };
        var edit = tree.Get(ScriptedAccessibleTree.EditId)!;
        var offset = AtSpiTextOffsets.ToOffset(edit.Text!.Value, edit.Text.CaretOffset);
        await using var harness = await AtSpiHandlerHarness.StartAsync(tree);

        var at = await ExtentsAsync(harness, offset);
        var elsewhere = await ExtentsAsync(harness, offset == 0 ? 1 : 0);
        tree.Caret = null;
        var unplaced = await ExtentsAsync(harness, offset);

        await Assert.That(at).IsEqualTo(caret);
        await Assert.That(elsewhere).IsNotEqualTo(caret);
        await Assert.That(unplaced).IsEqualTo(elsewhere);
    }

    /// <summary>Verifies that a field holding a secret is served as a password field.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Role_OfASecretFieldIsPasswordText()
    {
        var tree = new ScriptedAccessibleTree();
        var edit = tree.Get(ScriptedAccessibleTree.EditId)!;
        var secret = edit with { States = edit.States | AccessibleStates.Protected };

        await Assert.That(AtSpiRoles.NumberOf(secret)).IsEqualTo(AtSpiRoles.PasswordText);
        await Assert.That(AtSpiRoles.RoleNameOf(secret)).IsEqualTo("password text");
        await Assert.That(AtSpiRoles.NumberOf(edit)).IsEqualTo(AtSpiRoles.GetNumber(edit.Role));
        await Assert.That(AtSpiRoles.RoleNameOf(edit)).IsEqualTo(AtSpiRoles.GetName(edit.Role));
    }

    /// <summary>Verifies that a changed character of two halves is told whole, whichever side holds the whole one.</summary>
    /// <param name="old">The words before.</param>
    /// <param name="current">The words after.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("\U0001F600", "\U0001F601")]
    [Arguments("\uD83Dz", "\U0001F600")]
    [Arguments("\U0001F600", "\U0001FA00")]
    [Arguments("z\uDE00", "\U0001F600")]
    public async Task Change_WithinAPairTellsTheWholeCharacter(string old, string current)
    {
        await using var harness = await AtSpiHandlerHarness.StartAsync(new());
        var edit = harness.Tree.Get(ScriptedAccessibleTree.EditId)!;

        var signals = await ApplyAsync(
            harness,
            [new(AccessibleChangeKind.Text, edit.Id, edit with { Text = AccessibleText.Plain(old) }, edit with { Text = AccessibleText.Plain(current) })]);

        await Assert.That(signals.Select(static signal => signal.Detail)).IsEquivalentTo(["delete", Inserted]);
    }

    /// <summary>Verifies that every Value property answers for an element with a range, and with nothing for one without.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ValueProperties_AnswerWithAndWithoutAValue()
    {
        await using var harness = await AtSpiHandlerHarness.StartAsync(new());
        var button = harness.Tree.Get(ScriptedAccessibleTree.ButtonId)!;
        string[] numbers = ["MinimumValue", "MaximumValue", "MinimumIncrement", AtSpiValueMethods.CurrentValueProperty];
        var empty = new List<double>();
        var ranged = new List<double>();

        foreach (var name in numbers)
        {
            empty.Add(await NumberAsync(harness, name));
        }

        var noWords = await harness.GetStringPropertyAsync(ScriptedAccessibleTree.ButtonPath, AtSpiNames.ValueInterface, "Text");
        harness.Tree.Put(button with { Value = new(Before, Current, 1, Maximum, Asked) });
        foreach (var name in numbers)
        {
            ranged.Add(await NumberAsync(harness, name));
        }

        var words = await harness.GetStringPropertyAsync(ScriptedAccessibleTree.ButtonPath, AtSpiNames.ValueInterface, "Text");

        await Assert.That(empty).IsEquivalentTo([0D, 0D, 0D, 0D]);
        await Assert.That(ranged).IsEquivalentTo([1D, Maximum, Asked, Current]);
        await Assert.That(noWords).IsEqualTo(string.Empty);
        await Assert.That(words).IsEqualTo(Before);
    }

    /// <summary>Verifies that only an element whose value is a range offers the Value interface.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Interfaces_HoldValueOnlyForARange()
    {
        await using var harness = await AtSpiHandlerHarness.StartAsync(new());
        var button = harness.Tree.Get(ScriptedAccessibleTree.ButtonId)!;

        var plain = await InterfacesAsync(harness);
        harness.Tree.Put(button with { Value = AccessibleValue.Words(Before) });
        var worded = await InterfacesAsync(harness);
        harness.Tree.Put(button with { Value = new(string.Empty, Current, 0, Maximum, 1) });
        var ranged = await InterfacesAsync(harness);

        await Assert.That(plain).DoesNotContain(AtSpiNames.ValueInterface);
        await Assert.That(worded).DoesNotContain(AtSpiNames.ValueInterface);
        await Assert.That(ranged).Contains(AtSpiNames.ValueInterface);
    }

    /// <summary>Verifies that words that appear where there were none are told as put in, and typed text is left to tell itself.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Change_OfWordsFromNothingIsAnInsertion()
    {
        await using var harness = await AtSpiHandlerHarness.StartAsync(new());
        var button = harness.Tree.Get(ScriptedAccessibleTree.ButtonId)!;
        var edit = harness.Tree.Get(ScriptedAccessibleTree.EditId)!;
        var worded = button with { Value = AccessibleValue.Words(Before) };

        var signals = await ApplyAsync(
            harness,
            [
                new(AccessibleChangeKind.Value, button.Id, null, worded),
                new(AccessibleChangeKind.Value, button.Id, button, worded),
                new(AccessibleChangeKind.Value, edit.Id, edit, edit with { Value = AccessibleValue.Words(Before) }),
                new(AccessibleChangeKind.Value, button.Id, worded, null),
            ]);

        await Assert.That(signals.Select(static signal => signal.Detail)).IsEquivalentTo([Inserted, Inserted]);
    }

    /// <summary>Asks for a number over the Value interface.</summary>
    /// <param name="harness">The harness.</param>
    /// <param name="path">The element's path.</param>
    /// <returns>A task that completes when the server answers.</returns>
    private static Task<bool> SetAsync(AtSpiHandlerHarness harness, string path) =>
        harness.CallAsync(
            path,
            AtSpiNames.PropertiesInterface,
            "Set",
            "ssv",
            static (ref DBusMessageWriter writer) =>
            {
                writer.WriteString(AtSpiNames.ValueInterface);
                writer.WriteString(AtSpiValueMethods.CurrentValueProperty);
                writer.WriteVariantDouble(Asked);
            },
            static message => message.Type != DBusMessageType.Error ? true : throw new InvalidOperationException(message.ErrorName));

    /// <summary>Asks for the box of a character of the text field on the screen.</summary>
    /// <param name="harness">The harness.</param>
    /// <param name="offset">The character.</param>
    /// <returns>The box.</returns>
    private static Task<AccessibleBounds> ExtentsAsync(AtSpiHandlerHarness harness, int offset) =>
        harness.CallAsync(
            ScriptedAccessibleTree.EditPath,
            AtSpiNames.TextInterface,
            "GetCharacterExtents",
            "iu",
            (ref DBusMessageWriter writer) =>
            {
                writer.WriteInt32(offset);
                writer.WriteUInt32((uint)AtSpiCoordinateType.Screen);
            },
            static message =>
            {
                var reader = message.GetBodyReader();
                return new AccessibleBounds(reader.ReadInt32(), reader.ReadInt32(), reader.ReadInt32(), reader.ReadInt32());
            });

    /// <summary>Reads a number of the button's Value interface.</summary>
    /// <param name="harness">The harness.</param>
    /// <param name="name">The property.</param>
    /// <returns>The number.</returns>
    private static Task<double> NumberAsync(AtSpiHandlerHarness harness, string name) =>
        harness.CallAsync(
            ScriptedAccessibleTree.ButtonPath,
            AtSpiNames.PropertiesInterface,
            "Get",
            "ss",
            (ref DBusMessageWriter writer) =>
            {
                writer.WriteString(AtSpiNames.ValueInterface);
                writer.WriteString(name);
            },
            static message => message.GetBodyReader().ReadVariantDouble());

    /// <summary>Reads the interfaces the button offers.</summary>
    /// <param name="harness">The harness.</param>
    /// <returns>Their names.</returns>
    private static Task<string[]> InterfacesAsync(AtSpiHandlerHarness harness) =>
        harness.CallAsync(ScriptedAccessibleTree.ButtonPath, AtSpiNames.AccessibleInterface, "GetInterfaces", AtSpiReplies.ReadStringList);

    /// <summary>Applies changes and collects the signals they cause.</summary>
    /// <param name="harness">The harness.</param>
    /// <param name="changes">The changes.</param>
    /// <returns>The signals, oldest first.</returns>
    private static async Task<List<AtSpiSignal>> ApplyAsync(AtSpiHandlerHarness harness, AccessibleChange[] changes)
    {
        foreach (var change in changes)
        {
            harness.Apply(change);
        }

        harness.Apply(new(AccessibleChangeKind.Announcement, ScriptedAccessibleTree.WindowId, null, null) { Message = "done" });
        return await harness.CollectUntilAsync(Marker);
    }
}
