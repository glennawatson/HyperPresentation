// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Core.Layout;
using HyperPresentation.Testing;
using Microsoft.Extensions.Logging.Abstractions;

namespace HyperPresentation.Controls.Tests;

/// <summary>
/// Checks the members the build writes for each control marked with <see cref="GeneratedElementAttribute"/>, through the
/// interfaces callers use, for every kind of control.
/// </summary>
public sealed class GeneratedElementMembersTests
{
    /// <summary>A size other than the default, in device pixels.</summary>
    private const double Size = 40;

    /// <summary>A share of spare room other than the default.</summary>
    private const double Share = 2;

    /// <summary>A number of rows other than the default.</summary>
    private const int Rows = 3;

    /// <summary>Gets the name of every kind of control that can be made without arguments.</summary>
    /// <returns>The kinds' names.</returns>
    public static IEnumerable<string> ElementKindNames() => ElementKindCatalogue.All.Select(static kind => kind.Name);

    /// <summary>Gets the name of every kind of panel that can be made without arguments.</summary>
    /// <returns>The kinds' names.</returns>
    public static IEnumerable<string> PanelKindNames() => ElementKindCatalogue.All.Where(static kind => kind.Is<IPanel>()).Select(static kind => kind.Name);

    /// <summary>Gets the name of every kind of row view that can be made without arguments.</summary>
    /// <returns>The kinds' names.</returns>
    public static IEnumerable<string> RowViewKindNames() => ElementKindCatalogue.All.Where(static kind => kind.Is<IRowView>()).Select(static kind => kind.Name);

    /// <summary>Verifies that every control keeps the common settings in its element state and reads them back.</summary>
    /// <param name="name">The control kind's name.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [MethodDataSource(nameof(ElementKindNames))]
    public async Task CommonSettings_ReadBackWhatIsSet(string name)
    {
        using var element = Make<IElement>(name);
        element.IsEnabled = false;
        element.IsVisible = false;
        element.Width = Size;
        element.Height = Size;
        element.Grow = -Share;
        element.ToolTip = null!;
        element.Invalidate(true);
        element.Invalidate(false);

        using (Assert.Multiple())
        {
            await Assert.That(element.IsEnabled).IsFalse();
            await Assert.That(element.IsVisible).IsFalse();
            await Assert.That(element.Width).IsEqualTo(Size);
            await Assert.That(element.Height).IsEqualTo(Size);
            await Assert.That(element.Grow).IsEqualTo(0);
            await Assert.That(element.ToolTip).IsEmpty();
            await Assert.That(element.Name).IsEmpty();
            await Assert.That(element.Parent).IsNull();
            await Assert.That(element.Bounds).IsEqualTo(default(LayoutRect));
            await Assert.That(element.ElementState.Width).IsEqualTo(Size);
        }
    }

    /// <summary>Verifies that every panel adds, lists and removes children, and keeps its spacing and padding.</summary>
    /// <param name="name">The panel kind's name.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [MethodDataSource(nameof(PanelKindNames))]
    public async Task PanelMembers_KeepChildrenSpacingAndPadding(string name)
    {
        using var panel = Make<IPanel>(name);
        var before = panel.Children.Count;
        var child = new Label();
        panel.Add(child);
        panel.Spacing = Size;
        panel.Padding = Size;
        var added = panel.Children.Count;
        var removed = panel.Remove(child);
        var again = panel.Remove(child);
        child.Dispose();

        using (Assert.Multiple())
        {
            await Assert.That(added).IsEqualTo(before + 1);
            await Assert.That(removed).IsTrue();
            await Assert.That(again).IsFalse();
            await Assert.That(panel.Children.Count).IsEqualTo(before);
            await Assert.That(panel.Spacing).IsEqualTo(Size);
            await Assert.That(panel.Padding).IsEqualTo(Size);
            await Assert.That(panel.PanelState.Spacing).IsEqualTo(Size);
            await Assert.That(panel.Orientation).IsEqualTo(Kind(name).Marker!.Orientation);
        }
    }

    /// <summary>Verifies that every row view keeps how many rows it asks room for, and never fewer than one.</summary>
    /// <param name="name">The row view kind's name.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [MethodDataSource(nameof(RowViewKindNames))]
    public async Task RowViewMembers_KeepTheVisibleRows(string name)
    {
        using var view = Make<IRowView>(name);
        view.VisibleRows = Rows;
        var asked = view.VisibleRows;
        view.VisibleRows = -Rows;

        using (Assert.Multiple())
        {
            await Assert.That(asked).IsEqualTo(Rows);
            await Assert.That(view.VisibleRows).IsEqualTo(1);
            await Assert.That(view.RowViewState.VisibleRows).IsEqualTo(1);
        }
    }

    /// <summary>Verifies that the marker keeps the shape and direction it was given, and is vertical unless told otherwise.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Attribute_KeepsItsShapeAndOrientation()
    {
        var plain = new GeneratedElementAttribute(ElementShape.Plain);
        var row = new GeneratedElementAttribute(ElementShape.Children, Orientation.Horizontal);

        using (Assert.Multiple())
        {
            await Assert.That(plain.Shape).IsEqualTo(ElementShape.Plain);
            await Assert.That(plain.Orientation).IsEqualTo(Orientation.Vertical);
            await Assert.That(row.Shape).IsEqualTo(ElementShape.Children);
            await Assert.That(row.Orientation).IsEqualTo(Orientation.Horizontal);
        }
    }

    /// <summary>Verifies that an element reports to its host's logger, and to one that writes nothing when it has no host.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task LoggerOf_IsTheHostsOrNone()
    {
        var logger = new RecordingLogger();
        var loose = new Label();
        var column = new Column();
        var inside = new Label();
        column.Add(inside);
        using var frame = new CpuFrame(Rows, Rows);
        using var host = ElementHost.Attach(column, TestLook.For(frame.Shapes));
        host.Logger = logger;

        using (Assert.Multiple())
        {
            await Assert.That(ElementChanges.LoggerOf(loose)).IsSameReferenceAs(NullLogger.Instance);
            await Assert.That(ElementChanges.LoggerOf(inside)).IsSameReferenceAs(logger);
        }

        loose.Dispose();
        column.Dispose();
    }

    /// <summary>Makes a control of a kind.</summary>
    /// <typeparam name="T">The interface to use it through.</typeparam>
    /// <param name="name">The control kind's name.</param>
    /// <returns>The control.</returns>
    private static T Make<T>(string name)
        where T : IElement => (T)Kind(name).Make();

    /// <summary>Finds a control kind by its name.</summary>
    /// <param name="name">The kind's name.</param>
    /// <returns>The kind.</returns>
    private static ElementKind Kind(string name) => Array.Find(ElementKindCatalogue.All, kind => kind.Name == name)!;
}
