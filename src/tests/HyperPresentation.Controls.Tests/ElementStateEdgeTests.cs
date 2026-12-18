// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks that state a caller can set on an element takes values outside its range as the documented value, and never fails later.</summary>
public sealed class ElementStateEdgeTests
{
    /// <summary>Text with two links, so a label has runs to point at.</summary>
    private const string TwoLinks = "Go to [one](a) or [two](b).";

    /// <summary>A shortcut as written.</summary>
    private const string Chord = "Ctrl+S";

    /// <summary>A number below the one that means no run.</summary>
    private const int BeforeNone = -2;

    /// <summary>A number of columns that is more than one.</summary>
    private const int TwoColumns = 2;

    /// <summary>A number of seconds that no time span can hold.</summary>
    private const double TooManySeconds = 1e300;

    /// <summary>The seconds a step to a place the clamp leaves is measured from.</summary>
    private const double LongestPlaceSeconds = 1_000_000_000;

    /// <summary>Verifies a hovered or focused link that is no run reads back as none, and a run reads back as it was set.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task RichLabel_LinkThatIsNoRun_ReadsBackAsNone()
    {
        using var label = new RichLabel { Text = TwoLinks };
        var last = label.Runs.Length - 1;

        label.HoverLink = last;
        label.FocusLink = last;
        await Assert.That(label.HoverLink).IsEqualTo(last);
        await Assert.That(label.FocusLink).IsEqualTo(last);

        label.HoverLink = label.Runs.Length;
        label.FocusLink = BeforeNone;
        await Assert.That(label.HoverLink).IsEqualTo(-1);
        await Assert.That(label.FocusLink).IsEqualTo(-1);
    }

    /// <summary>Verifies a tile view with no or negative columns takes one column, so its rows can be counted.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TileView_ColumnsBelowOne_AreTakenAsOne()
    {
        using var view = new TileView { Columns = AtRunTime.Value(0) };
        await Assert.That(view.Columns).IsEqualTo(1);
        await Assert.That(view.RowCount).IsEqualTo(0);

        view.Columns = AtRunTime.Value(int.MinValue);
        await Assert.That(view.Columns).IsEqualTo(1);

        view.Columns = TwoColumns;
        await Assert.That(view.Columns).IsEqualTo(TwoColumns);
    }

    /// <summary>Verifies null written text reads back empty on a shortcut field and a menu item.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task WrittenShortcut_Null_ReadsBackEmpty()
    {
        using var field = new ShortcutField { Written = Chord };
        using var item = new MenuItem { WrittenShortcut = Chord };
        await Assert.That(field.Written).IsEqualTo(Chord);
        await Assert.That(item.WrittenShortcut).IsEqualTo(Chord);

        field.Written = null!;
        item.WrittenShortcut = null!;

        await Assert.That(field.Written).IsEqualTo(string.Empty);
        await Assert.That(item.WrittenShortcut).IsEqualTo(string.Empty);
    }

    /// <summary>Verifies a null clock source on a media player reads back as the system's.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task MediaPlayer_NullTime_ReadsBackAsSystemTime()
    {
        using var player = new MediaPlayer { Time = new OtherTime() };
        await Assert.That(player.Time).IsTypeOf<OtherTime>();

        player.Time = null!;

        await Assert.That(player.Time).IsEqualTo(TimeProvider.System);
    }

    /// <summary>Verifies a step by a number that is not finite is refused.</summary>
    /// <param name="seconds">The seconds.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(double.NaN)]
    [Arguments(double.PositiveInfinity)]
    [Arguments(double.NegativeInfinity)]
    public async Task MediaPlayer_StepByNonFiniteSeconds_IsRefused(double seconds)
    {
        using var player = new MediaPlayer();
        await Assert.That(() => player.Step(seconds)).Throws<ArgumentOutOfRangeException>();
    }

    /// <summary>Verifies a step by more seconds than a time span holds goes to the ends of the time instead of failing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task MediaPlayer_StepByHugeSeconds_StaysWithinTheTimeSpan()
    {
        using var player = new MediaPlayer();

        player.Step(TooManySeconds);
        await Assert.That(player.Position.TotalSeconds).IsEqualTo(LongestPlaceSeconds);

        player.Step(-TooManySeconds);
        await Assert.That(player.Position).IsEqualTo(TimeSpan.Zero);
    }

    /// <summary>Verifies a player in no window, with media waiting, opens nothing when asked to open what waits.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task MediaPlayer_OpenWaitingInNoWindow_OpensNothing()
    {
        using var player = new MediaPlayer();
        player.Load(new MemoryStream());

        player.OpenWaiting();

        await Assert.That(player.Session).IsNull();
    }

    /// <summary>A clock source that is not the system's.</summary>
    private sealed class OtherTime : TimeProvider;
}
