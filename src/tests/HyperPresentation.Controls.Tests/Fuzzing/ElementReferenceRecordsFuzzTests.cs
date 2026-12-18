// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Blocks;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>
/// Checks the records of the elements that point at other elements: two are equal, and hash alike, exactly when they point at the
/// same elements and carry the same numbers.
/// </summary>
public sealed class ElementReferenceRecordsFuzzTests
{
    /// <summary>Verifies that a request for a tab's menu counts its page, index and place.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task TabContextRequest_EqualityCountsEveryPart()
    {
        using var page = new TabPage();
        using var other = new TabPage();
        await Assert.That(() => Gen.Select(FuzzValues.Int, FuzzValues.Double, FuzzValues.Double, (index, x, y) => new TabContextRequest(page, index, x, y)).Equality(fields => fields
            .Compared(static (request, value) => request with { Page = value }, Gen.OneOf(page, other))
            .Compared(static (request, value) => request with { Index = value }, FuzzValues.Int)
            .Compared(static (request, value) => request with { X = value }, FuzzValues.Double)
            .Compared(static (request, value) => request with { Y = value }, FuzzValues.Double))).ThrowsNothing();
    }

    /// <summary>Verifies that a tab drag counts its page, place and target.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task TabDrag_EqualityCountsEveryPart()
    {
        using var page = new TabPage();
        using var other = new TabPage();
        await Assert.That(() => Gen.Select(FuzzValues.Double, FuzzValues.Double, FuzzValues.Int, (x, y, target) => new TabDrag(page, x, y, target)).Equality(fields => fields
            .Compared(static (drag, value) => drag with { Page = value }, Gen.OneOf(page, other))
            .Compared(static (drag, value) => drag with { X = value }, FuzzValues.Double)
            .Compared(static (drag, value) => drag with { Y = value }, FuzzValues.Double)
            .Compared(static (drag, value) => drag with { Target = value }, FuzzValues.Int))).ThrowsNothing();
    }

    /// <summary>Verifies that a request to move a tab counts its page and both indexes.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task TabReorderRequest_EqualityCountsEveryPart()
    {
        using var page = new TabPage();
        using var other = new TabPage();
        await Assert.That(() => Gen.Select(FuzzValues.Int, FuzzValues.Int, (from, to) => new TabReorderRequest(page, from, to)).Equality(fields => fields
            .Compared(static (request, value) => request with { Page = value }, Gen.OneOf(page, other))
            .Compared(static (request, value) => request with { FromIndex = value }, FuzzValues.Int)
            .Compared(static (request, value) => request with { ToIndex = value }, FuzzValues.Int))).ThrowsNothing();
    }

    /// <summary>Verifies that a stacked layer counts its root and focused element, which may be missing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task StackedLayer_EqualityCountsEveryPart()
    {
        using var root = new Column();
        using var other = new Column();
        using var focus = new Button();
        await Assert.That(() => Gen.Const(new StackedLayer(root, focus)).Equality(fields => fields
            .Compared(static (layer, value) => layer with { Root = value }, Gen.OneOf<IElement>(root, other))
            .Compared(static (layer, value) => layer with { Focused = value }, Gen.OneOf<IElement?>(focus, null)))).ThrowsNothing();
    }

    /// <summary>Verifies that the address of a part counts its owner and index.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task PartAddress_EqualityCountsEveryPart()
    {
        using var owner = new CalendarView();
        using var other = new CalendarView();
        await Assert.That(() => FuzzValues.Int.Select(index => new PartAddress(owner, index)).Equality(fields => fields
            .Compared(static (address, value) => address with { Owner = value }, Gen.OneOf<IAccessibleParts>(owner, other))
            .Compared(static (address, value) => address with { Index = value }, FuzzValues.Int))).ThrowsNothing();
    }

    /// <summary>Verifies that media settings count the platform, acceleration, window kind, sound and clock.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task MediaSettings_EqualityCountsEveryPart()
    {
        var platform = new ManagedMediaPlatform();
        var other = new ManagedMediaPlatform();
        var clock = TimeProvider.System;
        await Assert.That(() => Gen.Select(
            Gen.Enum<Acceleration>(),
            Gen.Bool,
            Gen.Bool,
            (acceleration, gpu, sound) => new MediaSettings(platform, acceleration, gpu, sound, clock)).Equality(fields => fields
            .Compared(static (settings, value) => settings with { Platform = value }, Gen.OneOf<IMediaPlatform>(platform, other))
            .Compared(static (settings, value) => settings with { Acceleration = value }, Gen.Enum<Acceleration>())
            .Compared(static (settings, value) => settings with { GpuWindow = value }, Gen.Bool)
            .Compared(static (settings, value) => settings with { Sound = value }, Gen.Bool))).ThrowsNothing();
    }

    /// <summary>Verifies that a rich run located in a line counts the run, width and start, and keeps its runs and typography.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task RichRunAt_EqualityCountsEveryPart()
    {
        RichRun[] runs = [new("text", RichRunKind.Plain, string.Empty)];
        await Assert.That(() => Gen.Select(
            FuzzValues.Int,
            FuzzValues.Double,
            FuzzValues.Int,
            (run, width, start) => new RichRunAt(runs, TextTypography.Default, run, width, start)).Equality(static fields => fields
            .Compared(static (at, value) => at with { Run = value }, FuzzValues.Int)
            .Compared(static (at, value) => at with { Width = value }, FuzzValues.Double)
            .Compared(static (at, value) => at with { Start = value }, FuzzValues.Int))).ThrowsNothing();
    }

    /// <summary>Verifies that a group of key binding rows counts its category and expander.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task KeyBindingEditorGroup_EqualityCountsEveryPart()
    {
        using var expander = new Expander();
        using var other = new Expander();
        await Assert.That(() => FuzzValues.Text.Select(text => new KeyBindingEditorGroup(text ?? string.Empty, expander)).Equality(fields => fields
            .Compared(static (group, value) => group with { Category = value }, FuzzValues.Text.Select(static text => text ?? string.Empty))
            .Compared(static (group, value) => group with { Expander = value }, Gen.OneOf(expander, other)))).ThrowsNothing();
    }

    /// <summary>Verifies that one row of the key binding editor counts its action, category and boxes.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task KeyBindingEditorRow_EqualityCountsEveryPart()
    {
        using var box = new Column();
        using var otherBox = new Column();
        using var chords = new Label();
        using var hint = new RichLabel();
        using var change = new Button();
        using var reset = new Button();
        using var otherButton = new Button();
        await Assert.That(() => FuzzValues.Text.Select(text => new KeyBindingEditorRow(text ?? string.Empty, "Category", box, chords, hint, change, reset)).Equality(fields => fields
            .Compared(static (row, value) => row with { ActionId = value }, FuzzValues.Text.Select(static text => text ?? string.Empty))
            .Compared(static (row, value) => row with { Category = value }, FuzzValues.Text.Select(static text => text ?? string.Empty))
            .Compared(static (row, value) => row with { Box = value }, Gen.OneOf(box, otherBox))
            .Compared(static (row, value) => row with { Change = value }, Gen.OneOf(change, otherButton))
            .Compared(static (row, value) => row with { Reset = value }, Gen.OneOf(reset, otherButton)))).ThrowsNothing();
    }
}
