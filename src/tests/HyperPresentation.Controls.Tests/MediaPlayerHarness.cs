// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Hosting;
using HyperPresentation.Testing;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Disposables;

namespace HyperPresentation.Controls.Tests;

/// <summary>A media player in a host with a window the test pumps, and what the player signalled.</summary>
[DebuggerDisplay("MediaPlayerHarness: {Player.Source}")]
internal sealed class MediaPlayerHarness : IAsyncDisposable
{
    /// <summary>The width of the window.</summary>
    private const int Width = 640;

    /// <summary>The height of the window.</summary>
    private const int Height = 480;

    /// <summary>The watches on the player's signals.</summary>
    private readonly MultipleDisposable _watches = [];

    /// <summary>Initializes a new instance of the <see cref="MediaPlayerHarness"/> class.</summary>
    /// <param name="platform">What the system gives the player.</param>
    internal MediaPlayerHarness(IMediaPlatform? platform)
        : this(platform, new())
    {
    }

    /// <summary>Initializes a new instance of the <see cref="MediaPlayerHarness"/> class around a player that is already set up.</summary>
    /// <param name="platform">What the system gives the player.</param>
    /// <param name="player">The player, which the harness owns.</param>
    internal MediaPlayerHarness(IMediaPlatform? platform, MediaPlayer player)
    {
        Window = new(Width, Height);
        Context = new(Window);
        Player = player;
        player.Sequencer = Context.Sequencer;
        Driver = new(Player, Width, Height);
        Driver.Host.Platform = Window;
        Driver.Host.Media = platform;
        _watches.Add(Player.Ended.SubscribeSafe(_ => EndedCount++));
        _watches.Add(Player.Failed.SubscribeSafe(Failures.Add));
        _watches.Add(Player.IsPlayingChanged.SubscribeSafe(Toggles.Add));
        _watches.Add(Player.PositionChanged.SubscribeSafe(Seeks.Add));
        _watches.Add(Player.AccelerationChanged.SubscribeSafe(Accelerations.Add));
    }

    /// <summary>Gets the window.</summary>
    internal FakeWindow Window { get; }

    /// <summary>Gets the context the player's worker posts to.</summary>
    internal WindowSynchronizationContext Context { get; }

    /// <summary>Gets the player.</summary>
    internal MediaPlayer Player { get; }

    /// <summary>Gets the driver that lays out, draws and sends events to the player.</summary>
    internal ElementDriver Driver { get; }

    /// <summary>Gets how many times the media ended.</summary>
    internal int EndedCount { get; private set; }

    /// <summary>Gets the failures signalled.</summary>
    internal List<string> Failures { get; } = [];

    /// <summary>Gets the changes of play and pause the user asked for.</summary>
    internal List<bool> Toggles { get; } = [];

    /// <summary>Gets the seeks the user made.</summary>
    internal List<TimeSpan> Seeks { get; } = [];

    /// <summary>Gets the changes of acceleration.</summary>
    internal List<Acceleration> Accelerations { get; } = [];

    /// <inheritdoc/>
    public async ValueTask DisposeAsync()
    {
        Driver.Dispose();
        Player.Dispose();

        // The file a player plays stays locked on Windows until its worker lets go, so what the harness keeps is disposed after that.
        await Player.Closing;
        _watches.Dispose();
        Window.Dispose();
    }

    /// <summary>Hands the harness something to dispose with it, such as the file the player plays.</summary>
    /// <param name="item">The item.</param>
    internal void Keep(IDisposable item) => _watches.Add(item);

    /// <summary>Runs the work the player posted until a condition holds.</summary>
    /// <param name="condition">What to wait for.</param>
    /// <param name="cancellationToken">Cancels the wait.</param>
    /// <returns>A task that completes when the condition holds.</returns>
    internal Task UntilAsync(Func<bool> condition, CancellationToken cancellationToken) => MediaWaits.UntilAsync(Context, condition, cancellationToken);
}
