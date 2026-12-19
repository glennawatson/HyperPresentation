// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Sheets;

namespace HyperPresentation.Controls.Tests;

/// <summary>Tests for the turn from one row to the next while a sheet view shows one at a time, read from the pixels of the frames.</summary>
public sealed class SheetTurnsTests
{
    /// <summary>The middle of the view, each way.</summary>
    private const int Middle = TurnedSheets.Middle;

    /// <summary>What a place shows when it is neither sheet.</summary>
    private const int Neither = TurnedSheets.Neither;

    /// <summary>A place near the start of the sheet, each way.</summary>
    private const int Near = 60;

    /// <summary>A place near its end.</summary>
    private const int Far = 540;

    /// <summary>A place past the middle.</summary>
    private const int Past = 400;

    /// <summary>A place before the middle.</summary>
    private const int Before = 200;

    /// <summary>A place in the part of a blind's strip that has opened.</summary>
    private const int Opened = Middle + 10;

    /// <summary>A place in the part that has not.</summary>
    private const int Shut = Middle + 60;

    /// <summary>A way in degrees: up.</summary>
    private const int Up = 90;

    /// <summary>A way in degrees: to the left.</summary>
    private const int Leftwards = 180;

    /// <summary>A way in degrees: down.</summary>
    private const int Down = 270;

    /// <summary>A scale at which a sheet flies in or out.</summary>
    private const double Small = 0.5;

    /// <summary>The seconds a turn takes.</summary>
    private const double Seconds = 2;

    /// <summary>The pixels between the places a dissolve is looked at.</summary>
    private const int Stride = 40;

    /// <summary>Half of a turn's time, at which its gentle start and end make it half played.</summary>
    private static readonly TimeSpan HalfTurn = TimeSpan.FromSeconds(Seconds / 2);

    /// <summary>Gives each effect with a place that shows the sheet reached and one that shows the sheet left, half way.</summary>
    /// <returns>The cases.</returns>
    public static IEnumerable<HalfwayCase> Cases() =>
    [
        new(Moving(SheetTurnEffect.Wipe, 0), Before, Middle, Past, Middle, 0),
        new(Moving(SheetTurnEffect.Wipe, Up), Middle, Past, Middle, Before, 0),
        new(Moving(SheetTurnEffect.Wipe, Leftwards), Past, Middle, Before, Middle, 0),
        new(Moving(SheetTurnEffect.Wipe, Down), Middle, Before, Middle, Past, 0),
        new(Moving(SheetTurnEffect.Split, 0) with { IsVertical = true }, Middle, Middle, Near, Middle, 0),
        new(Moving(SheetTurnEffect.Split, 0), Middle, Middle, Middle, Far, 0),
        new(Moving(SheetTurnEffect.Split, 0) with { IsVertical = true, IsInward = true }, Near, Middle, Middle, Middle, 0),
        new(Moving(SheetTurnEffect.Split, 0) with { IsInward = true }, Middle, Near, Middle, Middle, 0),
        new(Moving(SheetTurnEffect.Box, 0), Middle, Middle, Middle, Near, 0),
        new(Moving(SheetTurnEffect.Box, 0), Middle, Middle, Far, Middle, 0),
        new(Moving(SheetTurnEffect.Box, 0) with { IsInward = true }, Near, Near, Middle, Middle, 0),
        new(Moving(SheetTurnEffect.Blinds, 0), Middle, Opened, Middle, Shut, 0),
        new(Moving(SheetTurnEffect.Blinds, 0) with { IsVertical = true }, Opened, Middle, Shut, Middle, 0),
        new(Moving(SheetTurnEffect.Slide, 0), Near, Middle, Past, Middle, Neither),
        new(Moving(SheetTurnEffect.Slide, Leftwards), Far, Middle, Before, Middle, Neither),
        new(Moving(SheetTurnEffect.Push, 0), Near, Middle, Past, Middle, 0),
        new(Moving(SheetTurnEffect.Push, Up), Middle, Far, Middle, Near, 0),
        new(Moving(SheetTurnEffect.Push, Down), Middle, Near, Middle, Far, 0),
        new(Moving(SheetTurnEffect.Cover, 0), Near, Middle, Past, Middle, 0),
        new(Moving(SheetTurnEffect.Uncover, 0), Near, Middle, Far, Middle, 0),
    ];

    /// <summary>Verifies which sheet shows at two places half way through each effect, and that the sheet reached shows at both at its end.</summary>
    /// <param name="turned">The effect and the places.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [MethodDataSource(nameof(Cases))]
    public async Task Halfway_ShowsBothSheetsWhereTheEffectPutsThem(HalfwayCase turned)
    {
        ArgumentNullException.ThrowIfNull(turned);
        using var sheets = new TurnedSheets(turned.Turn);
        _ = await sheets.TurnAsync();

        sheets.Clock.Advance(HalfTurn);
        sheets.Paint();
        var animating = sheets.Host.IsAnimating;
        var reached = sheets.SheetAt(turned.ReachedX, turned.ReachedY);
        var left = sheets.SheetAt(turned.LeftX, turned.LeftY);
        sheets.Clock.Advance(HalfTurn);
        sheets.Paint();

        using (Assert.Multiple())
        {
            await Assert.That(reached).IsEqualTo(1);
            await Assert.That(left).IsEqualTo(turned.Left);
            await Assert.That(animating).IsTrue();
            await Assert.That(sheets.SheetAt(turned.ReachedX, turned.ReachedY)).IsEqualTo(1);
            await Assert.That(sheets.SheetAt(turned.LeftX, turned.LeftY)).IsEqualTo(1);
            await Assert.That(sheets.Host.IsAnimating).IsFalse();
        }
    }

    /// <summary>Verifies that a fade mixes the two sheets and ends on the one reached.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Fade_MixesTheSheets()
    {
        using var sheets = new TurnedSheets(Moving(SheetTurnEffect.Fade, 0));
        _ = await sheets.TurnAsync();

        var start = sheets.SheetAt(Middle, Middle);
        sheets.Clock.Advance(HalfTurn);
        sheets.Paint();
        var mixed = sheets.SheetAt(Middle, Middle);
        sheets.Clock.Advance(HalfTurn);
        sheets.Paint();

        await Assert.That(start).IsEqualTo(0);
        await Assert.That(mixed).IsEqualTo(Neither);
        await Assert.That(sheets.SheetAt(Middle, Middle)).IsEqualTo(1);
    }

    /// <summary>Verifies that a dissolve and a glitter show some cells of each sheet half way.</summary>
    /// <param name="effect">The effect.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(SheetTurnEffect.Dissolve)]
    [Arguments(SheetTurnEffect.Glitter)]
    public async Task Cells_OpenBitByBit(SheetTurnEffect effect)
    {
        using var sheets = new TurnedSheets(Moving(effect, 0));
        _ = await sheets.TurnAsync();
        sheets.Clock.Advance(HalfTurn);
        sheets.Paint();

        await Assert.That(sheets.Count(0)).IsGreaterThan(Stride * Stride);
        await Assert.That(sheets.Count(1)).IsGreaterThan(Stride * Stride);
    }

    /// <summary>Verifies that a sheet flying in or out is drawn smaller on its way than one that keeps its size.</summary>
    /// <param name="effect">The effect.</param>
    /// <param name="sheet">The sheet that flies.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(SheetTurnEffect.Cover, 1)]
    [Arguments(SheetTurnEffect.Uncover, 0)]
    public async Task Scale_FliesTheSheetSmaller(SheetTurnEffect effect, int sheet)
    {
        var turn = Moving(effect, Up);
        var whole = await FlownAsync(turn, sheet);
        var small = await FlownAsync(turn with { Scale = Small }, sheet);

        await Assert.That(small).IsLessThan(whole);
        await Assert.That(small).IsPositive();
    }

    /// <summary>Verifies that nothing is played without an effect or while motion is reduced.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Turn_IsAtOnceWithoutAnEffectOrMotion()
    {
        using var plain = new TurnedSheets(default);
        _ = await plain.TurnAsync();
        using var calm = new TurnedSheets(Moving(SheetTurnEffect.Wipe, 0));
        calm.Host.Look = calm.Host.Look with { ReduceMotion = true };
        _ = await calm.TurnAsync();

        using (Assert.Multiple())
        {
            await Assert.That(plain.SheetAt(Middle, Middle)).IsEqualTo(1);
            await Assert.That(calm.SheetAt(Middle, Middle)).IsEqualTo(1);
            await Assert.That(plain.Host.IsAnimating).IsFalse();
            await Assert.That(calm.Host.IsAnimating).IsFalse();
        }
    }

    /// <summary>Verifies that an effect the view does not know shows the sheet reached and nothing of the one left.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task UnknownEffect_ShowsTheSheetReached()
    {
        using var sheets = new TurnedSheets(Moving((SheetTurnEffect)(-1), 0));
        _ = await sheets.TurnAsync();

        await Assert.That(sheets.Count(0)).IsEqualTo(0);
        await Assert.That(sheets.SheetAt(Middle, Middle)).IsEqualTo(1);
    }

    /// <summary>Verifies that laying the sheets out another way ends a turn, and that showing every row again forgets the row shown.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Turn_EndsWhenTheLayoutChanges()
    {
        using var sheets = new TurnedSheets(Moving(SheetTurnEffect.Wipe, 0));
        _ = await sheets.TurnAsync();
        var playing = sheets.View.Turning.IsRunning;

        sheets.View.Zoom = 1 + Small;
        sheets.Paint();
        var stopped = sheets.View.Turning.IsRunning;
        sheets.View.IsPaged = false;
        sheets.Paint();

        await Assert.That(playing).IsTrue();
        await Assert.That(stopped).IsFalse();
        await Assert.That(sheets.View.Shown.Source).IsNull();
    }

    /// <summary>Makes a turn that moves one way.</summary>
    /// <param name="effect">The effect.</param>
    /// <param name="direction">The way, in degrees.</param>
    /// <returns>The turn.</returns>
    private static SheetTurn Moving(SheetTurnEffect effect, int direction) => new(effect, Seconds) { Direction = direction };

    /// <summary>Plays half of a turn and counts the pixels of a sheet.</summary>
    /// <param name="turn">The turn.</param>
    /// <param name="sheet">The sheet.</param>
    /// <returns>The count.</returns>
    private static async Task<int> FlownAsync(SheetTurn turn, int sheet)
    {
        using var sheets = new TurnedSheets(turn);
        _ = await sheets.TurnAsync();
        sheets.Clock.Advance(HalfTurn);
        sheets.Paint();
        return sheets.Count(sheet);
    }

    /// <summary>A turn, and two places to look at half way through it.</summary>
    /// <param name="Turn">The turn.</param>
    /// <param name="ReachedX">Across to a place that shows the sheet reached.</param>
    /// <param name="ReachedY">Down to it.</param>
    /// <param name="LeftX">Across to a place the sheet reached does not show at yet.</param>
    /// <param name="LeftY">Down to that place.</param>
    /// <param name="Left">What shows there: the sheet left, or neither.</param>
    public sealed record HalfwayCase(SheetTurn Turn, int ReachedX, int ReachedY, int LeftX, int LeftY, int Left);
}
