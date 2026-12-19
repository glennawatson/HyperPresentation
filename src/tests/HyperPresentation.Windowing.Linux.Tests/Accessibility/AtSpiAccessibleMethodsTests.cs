// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Core.Accessibility;
using HyperPresentation.Platform.Linux.Accessibility.AtSpi;
using HyperPresentation.Platform.Linux.DBus;
using static HyperPresentation.Windowing.Tests.Accessibility.AtSpiReplies;

namespace HyperPresentation.Windowing.Tests.Accessibility;

/// <summary>Calls the <c>org.a11y.atspi.Accessible</c> interface and the standard properties interface over a private bus, the way a screen reader does.</summary>
public sealed class AtSpiAccessibleMethodsTests
{
    /// <summary>The interface every element has.</summary>
    private const string Accessible = "org.a11y.atspi.Accessible";

    /// <summary>The method that gets a role.</summary>
    private const string RoleMethod = "GetRole";

    /// <summary>The method that gets a child by index.</summary>
    private const string ChildAtIndexMethod = "GetChildAtIndex";

    /// <summary>The method that gets the index among the parent's children.</summary>
    private const string IndexInParentMethod = "GetIndexInParent";

    /// <summary>The method that names a role.</summary>
    private const string RoleNameMethod = "GetRoleName";

    /// <summary>The standard introspection interface.</summary>
    private const string IntrospectableInterface = "org.freedesktop.DBus.Introspectable";

    /// <summary>The method that describes an element.</summary>
    private const string IntrospectMethod = "Introspect";

    /// <summary>The name of a property that the interfaces do not have.</summary>
    private const string MissingProperty = "NoSuchProperty";

    /// <summary>The signature of an index.</summary>
    private const string IndexSignature = "i";

    /// <summary>The index of the second child of the page.</summary>
    private const int SecondChild = 1;

    /// <summary>An index no element has a child at.</summary>
    private const int FarIndex = 7;

    /// <summary>The method that gives an element's relations.</summary>
    private const string RelationsMethod = "GetRelationSet";

    /// <summary>The number of properties the accessible interface has.</summary>
    private const int AccessibleProperties = 7;

    /// <summary>The number of children the page has.</summary>
    private const int PageChildren = 2;

    /// <summary>Verifies the role, the role names and the attributes of the button.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Accessible_ReportsRoleNamesAndAttributes()
    {
        await using var harness = await AtSpiHandlerHarness.StartAsync(new());

        var role = await harness.CallAsync(ScriptedAccessibleTree.ButtonPath, Accessible, RoleMethod, ReadUInt);
        var name = await harness.CallAsync(ScriptedAccessibleTree.ButtonPath, Accessible, RoleNameMethod, ReadString);
        var localized = await harness.CallAsync(ScriptedAccessibleTree.ButtonPath, Accessible, "GetLocalizedRoleName", ReadString);
        var attributes = await harness.CallAsync(ScriptedAccessibleTree.ButtonPath, Accessible, "GetAttributes", ReadMap);

        await Assert.That(role).IsEqualTo(AtSpiRoles.GetNumber(AccessibleRole.Button));
        await Assert.That(name).IsEqualTo("push button");
        await Assert.That(localized).IsEqualTo("push button");
        await Assert.That(attributes["toolkit"]).IsEqualTo("HyperPresentation");
    }

    /// <summary>Verifies the state set of the text box, sent as two numbers.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Accessible_ReportsTheStateSet()
    {
        await using var harness = await AtSpiHandlerHarness.StartAsync(new());

        var states = await harness.CallAsync(ScriptedAccessibleTree.EditPath, Accessible, "GetState", ReadUIntList);
        const AccessibleStates editStates = AccessibleStates.Enabled | AccessibleStates.Editable | AccessibleStates.Focusable;
        var expected = AtSpiStateMap.Split(AtSpiStateMap.ToMask(editStates, AccessibleRole.Edit));

        await Assert.That(states).IsEquivalentTo(expected);
    }

    /// <summary>Verifies the references an element gives to its application, its children and itself.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Accessible_ReportsItsPlaceInTheTree()
    {
        await using var harness = await AtSpiHandlerHarness.StartAsync(new());

        var application = await harness.CallAsync(ScriptedAccessibleTree.ButtonPath, Accessible, "GetApplication", ReadReferencePath);
        var child = await harness.CallAsync(ScriptedAccessibleTree.PagePath, Accessible, ChildAtIndexMethod, IndexSignature, WriteSecondChild, ReadReferencePath);
        var children = await harness.CallAsync(ScriptedAccessibleTree.PagePath, Accessible, "GetChildren", ReadReferencePaths);
        var index = await harness.CallAsync(ScriptedAccessibleTree.ButtonPath, Accessible, IndexInParentMethod, ReadInt);
        var rootIndex = await harness.CallAsync(AtSpiNames.RootPath, Accessible, IndexInParentMethod, ReadInt);
        var interfaces = await harness.CallAsync(ScriptedAccessibleTree.EditPath, Accessible, "GetInterfaces", ReadStringList);

        await Assert.That(application).IsEqualTo(AtSpiNames.RootPath);
        await Assert.That(child).IsEqualTo(ScriptedAccessibleTree.ButtonPath);
        await Assert.That(children).IsEquivalentTo([ScriptedAccessibleTree.EditPath, ScriptedAccessibleTree.ButtonPath]);
        await Assert.That(index).IsEqualTo(SecondChild);
        await Assert.That(rootIndex).IsEqualTo(-1);
        await Assert.That(interfaces).Contains(AtSpiNames.TextInterface);
        await Assert.That(interfaces).Contains(AtSpiNames.ActionInterface);
    }

    /// <summary>Verifies that an element whose parent is not in the tree has no index in it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Accessible_WithAParentThatIsMissingHasNoIndex()
    {
        var tree = new ScriptedAccessibleTree();
        tree.Put(tree.Get(ScriptedAccessibleTree.ButtonId)! with { ParentId = FarIndex });
        await using var harness = await AtSpiHandlerHarness.StartAsync(tree);

        var index = await harness.CallAsync(ScriptedAccessibleTree.ButtonPath, Accessible, IndexInParentMethod, ReadInt);

        await Assert.That(index).IsEqualTo(-1);
    }

    /// <summary>Verifies that an element that is not among its parent's children has no index in it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Accessible_NotListedByItsParentHasNoIndex()
    {
        var tree = new ScriptedAccessibleTree();
        tree.Put(tree.Get(ScriptedAccessibleTree.PageId)! with { Children = [ScriptedAccessibleTree.EditId] });
        await using var harness = await AtSpiHandlerHarness.StartAsync(tree);

        var index = await harness.CallAsync(ScriptedAccessibleTree.ButtonPath, Accessible, IndexInParentMethod, ReadInt);

        await Assert.That(index).IsEqualTo(-1);
    }

    /// <summary>Verifies that a child index out of range is an error and that an element answers an empty relation set.</summary>
    /// <param name="index">The index asked for.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(FarIndex)]
    [Arguments(-1)]
    public async Task Accessible_RefusesAChildThatIsNotThere(int index)
    {
        await using var harness = await AtSpiHandlerHarness.StartAsync(new());

        var relations = await harness.CallAsync(ScriptedAccessibleTree.ButtonPath, Accessible, RelationsMethod, ReadRelationCount);

        await Assert.That(relations).IsEqualTo(0);
        WriteCallArguments writeIndex = (ref DBusMessageWriter writer) => writer.WriteInt32(index);
        await Assert.That(async () => await harness.CallAsync(ScriptedAccessibleTree.PagePath, Accessible, ChildAtIndexMethod, IndexSignature, writeIndex, ReadReferencePath))
            .Throws<DBusErrorException>();
    }

    /// <summary>Verifies the string properties of an element.</summary>
    /// <param name="property">The property.</param>
    /// <param name="expected">The value.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("Name", "Window")]
    [Arguments("Description", "The window")]
    [Arguments("Locale", "")]
    [Arguments("AccessibleId", "2")]
    public async Task Properties_ReadAString(string property, string expected)
    {
        await using var harness = await AtSpiHandlerHarness.StartAsync(new());

        var value = await harness.GetStringPropertyAsync(ScriptedAccessibleTree.WindowPath, Accessible, property);

        await Assert.That(value).IsEqualTo(expected);
    }

    /// <summary>Verifies the child count and the parent of an element.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Properties_ReadTheChildCountAndTheParent()
    {
        await using var harness = await AtSpiHandlerHarness.StartAsync(new());

        var count = await harness.GetIntPropertyAsync(ScriptedAccessibleTree.PagePath, Accessible, "ChildCount");
        var parent = await harness.CallAsync(
            ScriptedAccessibleTree.PagePath,
            AtSpiNames.PropertiesInterface,
            "Get",
            "ss",
            static (ref DBusMessageWriter writer) =>
            {
                writer.WriteString(Accessible);
                writer.WriteString("Parent");
            },
            static message => message.GetBodyReader().ReadSignature());

        await Assert.That(count).IsEqualTo(PageChildren);
        await Assert.That(parent).IsEqualTo("(so)");
    }

    /// <summary>Verifies that all the properties of an interface are read at once, and that an interface without properties gives none.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Properties_AreReadAllAtOnce()
    {
        await using var harness = await AtSpiHandlerHarness.StartAsync(new());

        var all = await GetAllAsync(harness, Accessible);
        var none = await GetAllAsync(harness, AtSpiNames.ComponentInterface);

        await Assert.That(all).Contains("Name");
        await Assert.That(all.Length).IsEqualTo(AccessibleProperties);
        await Assert.That(none.Length).IsEqualTo(0);
    }

    /// <summary>Verifies the errors of the properties interface: no such property and an unknown method.</summary>
    /// <param name="member">The method.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("Get")]
    [Arguments("Set")]
    public async Task Properties_AnswerErrors(string member)
    {
        await using var harness = await AtSpiHandlerHarness.StartAsync(new());

        await Assert.That(async () => await harness.CallAsync(ScriptedAccessibleTree.WindowPath, AtSpiNames.PropertiesInterface, member, "ss", WriteInterfaceAndMissingProperty, ReadString))
            .Throws<DBusErrorException>();
    }

    /// <summary>Verifies the errors for a missing element, an unknown interface, an interface the element does not offer and an unknown method.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Requests_ThatCannotBeAnsweredAreErrors()
    {
        await using var harness = await AtSpiHandlerHarness.StartAsync(new());

        await Assert.That(async () => await harness.CallAsync(ScriptedAccessibleTree.MissingPath, Accessible, RoleMethod, ReadUInt)).Throws<DBusErrorException>();
        await Assert.That(async () => await harness.CallAsync("/org/a11y/atspi/accessible/not_a_number", Accessible, RoleMethod, ReadUInt)).Throws<DBusErrorException>();
        await Assert.That(async () => await harness.CallAsync(ScriptedAccessibleTree.ButtonPath, "org.example.Nothing", RoleMethod, ReadUInt)).Throws<DBusErrorException>();
        await Assert.That(async () => await harness.CallAsync(ScriptedAccessibleTree.ButtonPath, AtSpiNames.TextInterface, "GetText", ReadString)).Throws<DBusErrorException>();
        await Assert.That(async () => await harness.CallAsync(ScriptedAccessibleTree.ButtonPath, Accessible, "NoSuchMethod", ReadUInt)).Throws<DBusErrorException>();
    }

    /// <summary>Verifies that a request with missing arguments is answered with an error and does not stop the server.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Request_WithMissingArgumentsIsAnErrorAndTheServerKeepsAnswering()
    {
        await using var harness = await AtSpiHandlerHarness.StartAsync(new());

        await Assert.That(async () => await harness.CallAsync(ScriptedAccessibleTree.EditPath, AtSpiNames.TextInterface, "GetText", ReadString)).Throws<DBusErrorException>();
        var role = await harness.CallAsync(ScriptedAccessibleTree.EditPath, Accessible, RoleNameMethod, ReadString);

        await Assert.That(role).IsEqualTo("entry");
    }

    /// <summary>Verifies the introspection of an element and of a missing element.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Introspection_DescribesTheInterfacesOfAnElement()
    {
        await using var harness = await AtSpiHandlerHarness.StartAsync(new());

        var xml = await harness.CallAsync(ScriptedAccessibleTree.EditPath, IntrospectableInterface, IntrospectMethod, ReadString);

        await Assert.That(xml).Contains(AtSpiNames.TextInterface);
        await Assert.That(xml).Contains(AtSpiNames.ActionInterface);
        await Assert.That(xml).DoesNotContain(AtSpiNames.DocumentInterface);
        await Assert.That(async () => await harness.CallAsync(ScriptedAccessibleTree.MissingPath, IntrospectableInterface, IntrospectMethod, ReadString)).Throws<DBusErrorException>();
    }

    /// <summary>Verifies that the kind of a landmark is an attribute.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Accessible_ReportsTheKindOfALandmark()
    {
        var tree = new ScriptedAccessibleTree();
        tree.Put(tree.Get(ScriptedAccessibleTree.ButtonId)! with { LandmarkType = "navigation" });
        await using var harness = await AtSpiHandlerHarness.StartAsync(tree);

        var attributes = await harness.CallAsync(ScriptedAccessibleTree.ButtonPath, Accessible, "GetAttributes", ReadMap);

        await Assert.That(attributes["xml-roles"]).IsEqualTo("navigation");
    }

    /// <summary>Verifies that an element tells its hint and the name code gives it, and points at the label that names it, which points back.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Accessible_ReportsItsHintAndLabel()
    {
        const int OneRelation = 1;
        var tree = new ScriptedAccessibleTree();
        tree.Put(tree.Get(ScriptedAccessibleTree.ButtonId)! with { Hint = "Saves the file", Identifier = "save", LabelledBy = ScriptedAccessibleTree.EditId });
        tree.Put(tree.Get(ScriptedAccessibleTree.EditId)! with { LabelFor = ScriptedAccessibleTree.ButtonId });
        await using var harness = await AtSpiHandlerHarness.StartAsync(tree);

        var hint = await harness.GetStringPropertyAsync(ScriptedAccessibleTree.ButtonPath, Accessible, "HelpText");
        var identifier = await harness.GetStringPropertyAsync(ScriptedAccessibleTree.ButtonPath, Accessible, "AccessibleId");
        var named = await harness.CallAsync(ScriptedAccessibleTree.ButtonPath, Accessible, RelationsMethod, ReadRelationCount);
        var names = await harness.CallAsync(ScriptedAccessibleTree.EditPath, Accessible, RelationsMethod, ReadRelationCount);

        await Assert.That(hint).IsEqualTo("Saves the file");
        await Assert.That(identifier).IsEqualTo("save");
        await Assert.That(named).IsEqualTo(OneRelation);
        await Assert.That(names).IsEqualTo(OneRelation);
    }

    /// <summary>Verifies that the text properties of an element without text are zero characters and no caret.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Properties_OfTextOnAnElementWithoutTextAreEmpty()
    {
        await using var harness = await AtSpiHandlerHarness.StartAsync(new());

        var count = await harness.GetIntPropertyAsync(ScriptedAccessibleTree.ButtonPath, AtSpiNames.TextInterface, "CharacterCount");
        var caret = await harness.GetIntPropertyAsync(ScriptedAccessibleTree.ButtonPath, AtSpiNames.TextInterface, "CaretOffset");

        await Assert.That(count).IsEqualTo(0);
        await Assert.That(caret).IsEqualTo(-1);
    }

    /// <summary>Verifies that a request without an interface, or for a path that is not a number, is an error.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Request_WithoutAnInterfaceOrANumberIsAnError()
    {
        await using var harness = await AtSpiHandlerHarness.StartAsync(new());

        await Assert.That(async () => await harness.CallAsync(ScriptedAccessibleTree.ButtonPath, null!, RoleMethod, null, null, ReadUInt)).Throws<DBusErrorException>();
        await Assert.That(async () => await harness.CallAsync("/org/a11y/atspi/accessible/abc", IntrospectableInterface, IntrospectMethod, ReadString)).Throws<DBusErrorException>();
    }

    /// <summary>Reads all the properties of an interface of the window.</summary>
    /// <param name="harness">The harness.</param>
    /// <param name="interfaceName">The interface.</param>
    /// <returns>The names of the properties.</returns>
    private static Task<string[]> GetAllAsync(AtSpiHandlerHarness harness, string interfaceName) =>
        harness.CallAsync(
            ScriptedAccessibleTree.WindowPath,
            AtSpiNames.PropertiesInterface,
            "GetAll",
            "s",
            (ref DBusMessageWriter writer) => writer.WriteString(interfaceName),
            ReadPropertyNames);

    /// <summary>Writes the index of the page's second child.</summary>
    /// <param name="writer">The writer.</param>
    private static void WriteSecondChild(ref DBusMessageWriter writer) => writer.WriteInt32(SecondChild);

    /// <summary>Writes the name of an interface and a property that does not exist.</summary>
    /// <param name="writer">The writer.</param>
    private static void WriteInterfaceAndMissingProperty(ref DBusMessageWriter writer)
    {
        writer.WriteString(Accessible);
        writer.WriteString(MissingProperty);
    }
}
