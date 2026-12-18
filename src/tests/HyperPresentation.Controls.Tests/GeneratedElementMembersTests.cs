// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Testing;
using Microsoft.Extensions.Logging.Abstractions;

namespace HyperPresentation.Controls.Tests;

/// <summary>
/// Checks the marker that has the build write a control's members, and the logger those members report to. Each control's own tests
/// check the members written for it.
/// </summary>
public sealed class GeneratedElementMembersTests
{
    /// <summary>The side of the frame the logger test draws into.</summary>
    private const int Side = 3;

    /// <summary>Verifies that the shape interface a control lists gives it the members of that shape, and a row runs across while a column runs down.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ShapeInterface_GivesTheControlItsShapeAndOrientation()
    {
        using var label = new Label();
        using var row = new Row();
        using var column = new Column();
        using var list = new Table();

        using (Assert.Multiple())
        {
            await Assert.That(label).IsAssignableTo<IElement>();
            await Assert.That(row).IsAssignableTo<IPanel>();
            await Assert.That(row.Orientation).IsEqualTo(Orientation.Horizontal);
            await Assert.That(column.Orientation).IsEqualTo(Orientation.Vertical);
            await Assert.That(list).IsAssignableTo<IRowView>();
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
        using var frame = new CpuFrame(Side, Side);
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
}
