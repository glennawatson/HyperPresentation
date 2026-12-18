// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Core.Input;
using HyperPresentation.Core.Layout;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>
/// Checks the small records of the elements: two are equal, and hash alike, exactly when every one of their parts is, whatever
/// the numbers, including NaN, the infinities and the extremes.
/// </summary>
public sealed class ElementRecordsFuzzTests
{
    /// <summary>Gets any rectangle, with the awkward numbers now and then.</summary>
    private static Gen<LayoutRect> Rects { get; } = Gen.Select(
        FuzzValues.Double,
        FuzzValues.Double,
        FuzzValues.Double,
        FuzzValues.Double,
        static (x, y, width, height) => new LayoutRect(x, y, width, height));

    /// <summary>Gets any text, including empty and long text.</summary>
    private static Gen<string> Words { get; } = FuzzValues.Text.Select(static text => text ?? string.Empty);

    /// <summary>Verifies that a choice of acceleration counts its mode and reason.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AccelerationChoice_EqualityCountsEveryPart() =>
        await Assert.That(static () => Gen.Select(Gen.Enum<Acceleration>(), Words, static (mode, reason) => new AccelerationChoice(mode, null, reason)).Equality(static fields => fields
            .Compared(static (choice, value) => choice with { Mode = value }, Gen.Enum<Acceleration>())
            .Compared(static (choice, value) => choice with { Reason = value }, Words))).ThrowsNothing();

    /// <summary>Verifies that access text counts its shown text, index and key.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AccessText_EqualityCountsEveryPart() =>
        await Assert.That(static () => Gen.Select(Words, FuzzValues.Int, Gen.Enum<Key>(), static (shown, index, key) => new AccessText(shown, index, key)).Equality(static fields => fields
            .Compared(static (text, value) => text with { Shown = value }, Words)
            .Compared(static (text, value) => text with { Index = value }, FuzzValues.Int)
            .Compared(static (text, value) => text with { Key = value }, Gen.Enum<Key>()))).ThrowsNothing();

    /// <summary>Verifies that an accessible part counts every one of its parts.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AccessiblePart_EqualityCountsEveryPart() =>
        await Assert.That(static () => Gen.Select(
            Words,
            Words,
            Gen.Bool,
            Gen.Bool,
            Rects,
            static (name, description, selected, disabled, bounds) => new AccessiblePart(name, description, selected, disabled, bounds)).Equality(static fields => fields
            .Compared(static (part, value) => part with { Name = value }, Words)
            .Compared(static (part, value) => part with { Description = value }, Words)
            .Compared(static (part, value) => part with { IsSelected = value }, Gen.Bool)
            .Compared(static (part, value) => part with { IsDisabled = value }, Gen.Bool)
            .Compared(static (part, value) => part with { Bounds = value }, Rects))).ThrowsNothing();

    /// <summary>Verifies that a scroll bar press counts its axis and thumb grab, and that no grab differs from a grab at zero.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task CanvasBarPress_EqualityCountsEveryPart() =>
        await Assert.That(static () => Gen.Select(Gen.Enum<Orientation>(), FuzzValues.Double.Nullable(), static (axis, grab) => new CanvasBarPress(axis, grab)).Equality(static fields => fields
            .Compared(static (press, value) => press with { Axis = value }, Gen.Enum<Orientation>())
            .Compared(static (press, value) => press with { ThumbGrab = value }, FuzzValues.Double.Nullable()))).ThrowsNothing();

    /// <summary>Verifies that a colour plane counts its bar, across and up values.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task ColorPlane_EqualityCountsEveryPart() =>
        await Assert.That(static () => Gen.Select(FuzzValues.Float, FuzzValues.Float, FuzzValues.Float, static (bar, across, up) => new ColorPlane(bar, across, up)).Equality(static fields => fields
            .Compared(static (plane, value) => plane with { Bar = value }, FuzzValues.Float)
            .Compared(static (plane, value) => plane with { Across = value }, FuzzValues.Float)
            .Compared(static (plane, value) => plane with { Up = value }, FuzzValues.Float))).ThrowsNothing();

    /// <summary>Verifies that the room a dock panel has used counts its four numbers.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task DockRoom_EqualityCountsEveryPart() =>
        await Assert.That(static () => Gen.Select(
            FuzzValues.Double,
            FuzzValues.Double,
            FuzzValues.Double,
            FuzzValues.Double,
            static (usedWidth, usedHeight, mostWidth, mostHeight) => new DockRoom(usedWidth, usedHeight, mostWidth, mostHeight)).Equality(static fields => fields
            .Compared(static (room, value) => room with { UsedWidth = value }, FuzzValues.Double)
            .Compared(static (room, value) => room with { UsedHeight = value }, FuzzValues.Double)
            .Compared(static (room, value) => room with { MostWidth = value }, FuzzValues.Double)
            .Compared(static (room, value) => room with { MostHeight = value }, FuzzValues.Double))).ThrowsNothing();

    /// <summary>Verifies that a level fill counts its colour and model.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task LevelFill_EqualityCountsEveryPart() =>
        await Assert.That(static () => Gen.Select(Gen.UInt, Gen.Enum<ColorModel>(), static (rgb, model) => new LevelFill(rgb, model)).Equality(static fields => fields
            .Compared(static (fill, value) => fill with { Rgb = value }, Gen.UInt)
            .Compared(static (fill, value) => fill with { Model = value }, Gen.Enum<ColorModel>()))).ThrowsNothing();

    /// <summary>Verifies that a square fill counts its hue and model.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task SquareFill_EqualityCountsEveryPart() =>
        await Assert.That(static () => Gen.Select(FuzzValues.Float, Gen.Enum<ColorModel>(), static (hue, model) => new SquareFill(hue, model)).Equality(static fields => fields
            .Compared(static (fill, value) => fill with { Hue = value }, FuzzValues.Float)
            .Compared(static (fill, value) => fill with { Model = value }, Gen.Enum<ColorModel>()))).ThrowsNothing();

    /// <summary>Verifies that a media request counts its position, play flag and preview flag.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task MediaRequest_EqualityCountsEveryPart() =>
        await Assert.That(static () => Gen.Select(FuzzValues.Double, Gen.Bool, Gen.Bool, static (position, play, preview) => new MediaRequest(position, play, preview)).Equality(static fields => fields
            .Compared(static (request, value) => request with { Position = value }, FuzzValues.Double)
            .Compared(static (request, value) => request with { Play = value }, Gen.Bool)
            .Compared(static (request, value) => request with { Preview = value }, Gen.Bool))).ThrowsNothing();

    /// <summary>Verifies that media information counts every one of its parts.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task MediaInfo_EqualityCountsEveryPart() =>
        await Assert.That(static () => Gen.Select(
            Gen.TimeSpan,
            Gen.Enum<Acceleration>(),
            Words,
            Gen.Bool,
            Gen.Bool,
            static (duration, mode, reason, video, sound) => new MediaInfo(duration, mode, reason, video, sound)).Equality(static fields => fields
            .Compared(static (info, value) => info with { Duration = value }, Gen.TimeSpan)
            .Compared(static (info, value) => info with { Mode = value }, Gen.Enum<Acceleration>())
            .Compared(static (info, value) => info with { Reason = value }, Words)
            .Compared(static (info, value) => info with { HasVideo = value }, Gen.Bool)
            .Compared(static (info, value) => info with { HasSound = value }, Gen.Bool))).ThrowsNothing();

    /// <summary>Verifies that a place in rich text counts its position, line and widest line.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task RichPlace_EqualityCountsEveryPart() =>
        await Assert.That(static () => Gen.Select(FuzzValues.Double, FuzzValues.Int, FuzzValues.Double, static (x, line, widest) => new RichPlace(x, line, widest)).Equality(static fields => fields
            .Compared(static (place, value) => place with { X = value }, FuzzValues.Double)
            .Compared(static (place, value) => place with { Line = value }, FuzzValues.Int)
            .Compared(static (place, value) => place with { Widest = value }, FuzzValues.Double))).ThrowsNothing();

    /// <summary>Verifies that a run of rich text counts its text, kind and target.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task RichRun_EqualityCountsEveryPart() =>
        await Assert.That(static () => Gen.Select(Words, Gen.Enum<RichRunKind>(), Words, static (text, kind, target) => new RichRun(text, kind, target)).Equality(static fields => fields
            .Compared(static (run, value) => run with { Text = value }, Words)
            .Compared(static (run, value) => run with { Kind = value }, Gen.Enum<RichRunKind>())
            .Compared(static (run, value) => run with { Target = value }, Words))).ThrowsNothing();

    /// <summary>Verifies that a range of characters counts its first and last.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task RuneRange_EqualityCountsEveryPart() =>
        await Assert.That(static () => Gen.Select(FuzzValues.Int, FuzzValues.Int, static (first, last) => new RuneRange(first, last)).Equality(static fields => fields
            .Compared(static (range, value) => range with { First = value }, FuzzValues.Int)
            .Compared(static (range, value) => range with { Last = value }, FuzzValues.Int))).ThrowsNothing();

    /// <summary>Verifies that a place in a set counts its position and size.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task SetPlace_EqualityCountsEveryPart() =>
        await Assert.That(static () => Gen.Select(FuzzValues.Int, FuzzValues.Int, static (position, size) => new SetPlace(position, size)).Equality(static fields => fields
            .Compared(static (place, value) => place with { Position = value }, FuzzValues.Int)
            .Compared(static (place, value) => place with { Size = value }, FuzzValues.Int))).ThrowsNothing();

    /// <summary>Verifies that shape colours count their fill and stroke.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task ShapeColors_EqualityCountsEveryPart() =>
        await Assert.That(static () => Gen.Select(Gen.UInt, Gen.UInt, static (fill, stroke) => new ShapeColors(fill, stroke)).Equality(static fields => fields
            .Compared(static (colors, value) => colors with { Fill = value }, Gen.UInt)
            .Compared(static (colors, value) => colors with { Stroke = value }, Gen.UInt))).ThrowsNothing();

    /// <summary>Verifies that a written shortcut counts its key, modifiers and symbols flag.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task ShortcutWritten_EqualityCountsEveryPart() =>
        await Assert.That(static () => Gen.Select(
            FuzzInputs.Key,
            FuzzInputs.Modifiers,
            Gen.Bool,
            static (key, modifiers, symbols) => new ShortcutWritten(key, modifiers, symbols)).Equality(static fields => fields
            .Compared(static (written, value) => written with { Key = value }, FuzzInputs.Key)
            .Compared(static (written, value) => written with { Modifiers = value }, FuzzInputs.Modifiers)
            .Compared(static (written, value) => written with { Symbols = value }, Gen.Bool))).ThrowsNothing();

    /// <summary>Verifies that a text review counts its text, which may be missing, and its caret.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task TextReview_EqualityCountsEveryPart() =>
        await Assert.That(static () => Gen.Select(FuzzValues.Text, FuzzValues.Int, static (text, caret) => new TextReview(text, caret)).Equality(static fields => fields
            .Compared(static (review, value) => review with { Text = value }, FuzzValues.Text)
            .Compared(static (review, value) => review with { Caret = value }, FuzzValues.Int))).ThrowsNothing();

    /// <summary>Verifies that a tree row counts its node, depth and parent.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task TreeRow_EqualityCountsEveryPart()
    {
        var node = new TreeNode("node", []);
        var other = new TreeNode("other", []);
        await Assert.That(() => Gen.Select(FuzzValues.Int, FuzzValues.Int, (depth, parent) => new TreeRow(node, depth, parent)).Equality(fields => fields
            .Compared(static (row, value) => row with { Node = value }, Gen.OneOf(node, other))
            .Compared(static (row, value) => row with { Depth = value }, FuzzValues.Int)
            .Compared(static (row, value) => row with { Parent = value }, FuzzValues.Int))).ThrowsNothing();
    }

    /// <summary>Verifies that a toast note counts its text, kind, start, duration and action text.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task ToastNote_EqualityCountsEveryPart() =>
        await Assert.That(static () => Gen.Select(
            Words,
            Gen.Enum<InfoKind>(),
            Gen.Long,
            Gen.TimeSpan,
            static (text, kind, shown, duration) => new ToastNote(text, kind, shown, duration)).Equality(static fields => fields
            .Compared(static (note, value) => note with { Text = value }, Words)
            .Compared(static (note, value) => note with { Kind = value }, Gen.Enum<InfoKind>())
            .Compared(static (note, value) => note with { Shown = value }, Gen.Long)
            .Compared(static (note, value) => note with { Duration = value }, Gen.TimeSpan)
            .Compared(static (note, value) => note with { ActionText = value }, Words))).ThrowsNothing();

    /// <summary>Verifies that the rules for text counts the length, casing, set and allowed characters, and that none are active only when all are off.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task TextRules_EqualityCountsEveryPart_AndNoneIsInactive()
    {
        var allowed = CharacterRanges.Parse("a-z");
        var others = CharacterRanges.Parse("0-9");
        await Assert.That(() => Gen.Select(
            FuzzValues.Int,
            Gen.Enum<TextCasing>(),
            Gen.Enum<TextCharacterSet>(),
            (length, casing, set) => new TextRules(length, casing, set, allowed)).Equality(fields => fields
            .Compared(static (rules, value) => rules with { MaxLength = value }, FuzzValues.Int)
            .Compared(static (rules, value) => rules with { Casing = value }, Gen.Enum<TextCasing>())
            .Compared(static (rules, value) => rules with { Set = value }, Gen.Enum<TextCharacterSet>())
            .Compared(static (rules, value) => rules with { Allowed = value }, Gen.OneOf(allowed, others)))).ThrowsNothing();
        var checkedCases = 0;
        Gen.Int[int.MinValue, 0].Sample(
            length =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                return !new TextRules(length, TextCasing.None, TextCharacterSet.Any, null).IsActive;
            },
            iter: FuzzCounts.Iterations);

        using (Assert.Multiple())
        {
            await Assert.That(checkedCases).IsGreaterThan(0);
            await Assert.That(TextRules.None.IsActive).IsFalse();
        }
    }
}
