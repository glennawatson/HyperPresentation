// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Platform.Linux.Accessibility.AtSpi;
using HyperPresentation.Platform.Linux.DBus;
using static HyperPresentation.Windowing.Tests.Accessibility.AtSpiReplies;

namespace HyperPresentation.Windowing.Tests.Accessibility;

/// <summary>Calls the <c>org.a11y.atspi.Component</c> interface over a private bus, the way a screen reader does.</summary>
public sealed class AtSpiComponentMethodsTests
{
    /// <summary>The coordinate type of the whole screen.</summary>
    private const uint Screen = 0;

    /// <summary>The coordinate type of the window.</summary>
    private const uint InWindow = 1;

    /// <summary>The coordinate type of the parent.</summary>
    private const uint InParent = 2;

    /// <summary>The signature of a point and a coordinate type.</summary>
    private const string PointSignature = "iiu";

    /// <summary>The signature of a coordinate type.</summary>
    private const string TypeSignature = "u";

    /// <summary>A place inside the text box, from the window's corner.</summary>
    private const int InsideTextBox = 15;

    /// <summary>A place far outside every element.</summary>
    private const int FarAway = 5000;

    /// <summary>The distance of the text box from the window's corner.</summary>
    private const int TextBoxInset = 10;

    /// <summary>The width of the text box.</summary>
    private const int TextBoxWidth = 200;

    /// <summary>The height of the text box.</summary>
    private const int TextBoxHeight = 40;

    /// <summary>The layer of ordinary controls.</summary>
    private const uint WidgetLayer = 3;

    /// <summary>Verifies the box of the text box in each coordinate space.</summary>
    /// <param name="coordinateType">The coordinate type.</param>
    /// <param name="x">The expected left edge.</param>
    /// <param name="y">The expected top edge.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(Screen, ScriptedAccessibleTree.WindowX + TextBoxInset, ScriptedAccessibleTree.WindowY + TextBoxInset)]
    [Arguments(InWindow, TextBoxInset, TextBoxInset)]
    [Arguments(InParent, TextBoxInset, TextBoxInset)]
    public async Task Component_ReportsGeometryInACoordinateSpace(uint coordinateType, int x, int y)
    {
        await using var harness = await AtSpiHandlerHarness.StartAsync(new());
        WriteCallArguments writeType = (ref DBusMessageWriter writer) => writer.WriteUInt32(coordinateType);

        var box = await CallEditAsync(harness, "GetExtents", TypeSignature, writeType, ReadBox);
        var position = await CallEditAsync(harness, "GetPosition", TypeSignature, writeType, ReadTwoInts);
        var size = await CallEditAsync(harness, "GetSize", null, null, ReadTwoInts);
        Box expected = new(x, y, TextBoxWidth, TextBoxHeight);

        await Assert.That(box).IsEqualTo(expected);
        await Assert.That(position.X).IsEqualTo(x);
        await Assert.That(position.Y).IsEqualTo(y);
        await Assert.That(size.X).IsEqualTo(TextBoxWidth);
        await Assert.That(size.Y).IsEqualTo(TextBoxHeight);
    }

    /// <summary>Verifies whether a point is inside the text box.</summary>
    /// <param name="x">The horizontal place, from the window's corner.</param>
    /// <param name="y">The vertical place, from the window's corner.</param>
    /// <param name="expected">Whether the point is inside.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(InsideTextBox, InsideTextBox, true)]
    [Arguments(FarAway, FarAway, false)]
    public async Task Component_TellsWhetherAPointIsInside(int x, int y, bool expected) =>
        await Assert.That(await CallAtPointAsync("Contains", x, y, InWindow, ReadBool)).IsEqualTo(expected);

    /// <summary>Verifies the element found at a point.</summary>
    /// <param name="x">The horizontal place, from the window's corner.</param>
    /// <param name="y">The vertical place, from the window's corner.</param>
    /// <param name="coordinateType">The coordinate type.</param>
    /// <param name="expected">The path of the element found.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(InsideTextBox, InsideTextBox, InWindow, ScriptedAccessibleTree.EditPath)]
    [Arguments(FarAway, FarAway, Screen, "/org/a11y/atspi/null")]
    public async Task Component_FindsTheElementAtAPoint(int x, int y, uint coordinateType, string expected) =>
        await Assert.That(await CallAtPointAsync("GetAccessibleAtPoint", x, y, coordinateType, ReadReferencePath)).IsEqualTo(expected);

    /// <summary>Verifies the fixed answers of the component interface.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Component_AnswersFixedValues()
    {
        await using var harness = await AtSpiHandlerHarness.StartAsync(new());

        var layer = await CallEditAsync(harness, "GetLayer", null, null, ReadUInt);
        var order = await CallEditAsync(harness, "GetMDIZOrder", null, null, ReadShort);
        var alpha = await CallEditAsync(harness, "GetAlpha", null, null, ReadDouble);

        await Assert.That(layer).IsEqualTo(WidgetLayer);
        await Assert.That(order).IsEqualTo((short)0);
        await Assert.That(alpha).IsEqualTo(1D);
    }

    /// <summary>Verifies that focus is handed to the tree.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Component_GrabsFocusThroughTheTree()
    {
        var tree = new ScriptedAccessibleTree();
        await using var harness = await AtSpiHandlerHarness.StartAsync(tree);

        var focused = await CallEditAsync(harness, "GrabFocus", null, null, ReadBool);

        await Assert.That(focused).IsTrue();
        await Assert.That(tree.LastFocus).IsEqualTo(ScriptedAccessibleTree.EditId);
    }

    /// <summary>Verifies that the setters a screen reader never needs are refused.</summary>
    /// <param name="member">The method.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("SetExtents")]
    [Arguments("SetPosition")]
    [Arguments("SetSize")]
    [Arguments("ScrollTo")]
    [Arguments("ScrollToPoint")]
    public async Task Component_RefusesToMoveOrScroll(string member)
    {
        await using var harness = await AtSpiHandlerHarness.StartAsync(new());

        var done = await CallEditAsync(harness, member, null, null, ReadBool);

        await Assert.That(done).IsFalse();
    }

    /// <summary>Starts a harness and calls a component method that takes a point on the text box.</summary>
    /// <typeparam name="T">The type of the result.</typeparam>
    /// <param name="member">The method.</param>
    /// <param name="x">The horizontal place.</param>
    /// <param name="y">The vertical place.</param>
    /// <param name="coordinateType">What the place is measured from.</param>
    /// <param name="reader">Reads the result.</param>
    /// <returns>The result.</returns>
    private static async Task<T> CallAtPointAsync<T>(string member, int x, int y, uint coordinateType, Func<DBusMessage, T> reader)
    {
        await using var harness = await AtSpiHandlerHarness.StartAsync(new());
        return await CallEditAsync(harness, member, PointSignature, (ref DBusMessageWriter writer) => WritePoint(ref writer, x, y, coordinateType), reader);
    }

    /// <summary>Calls a component method on the text box.</summary>
    /// <typeparam name="T">The type of the result.</typeparam>
    /// <param name="harness">The harness.</param>
    /// <param name="member">The method.</param>
    /// <param name="signature">The signature of the arguments, or <see langword="null"/>.</param>
    /// <param name="arguments">Writes the arguments, or <see langword="null"/>.</param>
    /// <param name="reader">Reads the result.</param>
    /// <returns>The result.</returns>
    private static Task<T> CallEditAsync<T>(AtSpiHandlerHarness harness, string member, string? signature, WriteCallArguments? arguments, Func<DBusMessage, T> reader) =>
        harness.CallAsync(ScriptedAccessibleTree.EditPath, AtSpiNames.ComponentInterface, member, signature, arguments, reader);
}
