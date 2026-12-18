// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks how a <see cref="MediaPlayer"/> opens its media: whether it plays at once, and which context its worker reports to.</summary>
public sealed class MediaPlayerOpeningTests
{
    /// <summary>The grey of the second picture of the test video.</summary>
    private const byte Grey = 100;

    /// <summary>The seconds of media the tests open.</summary>
    private static readonly TimeSpan Length = TimeSpan.FromSeconds(10);

    /// <summary>The greys of the pictures of the test video.</summary>
    private static readonly byte[] Shades = [0, Grey];

    /// <summary>Verifies that a player that waited for a window with its source set, and was told to play meanwhile, plays as soon as it opens.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Source_AfterPlayWasAsked_OpensPlaying(CancellationToken cancellationToken)
    {
        var file = await MediaFiles.WriteVideoAsync(Shades, Length, cancellationToken);
        var player = new MediaPlayer { Source = file.Path };
        await using var harness = new MediaPlayerHarness(new FakeMediaPlatform(false, null), player);
        harness.Keep(file);

        player.Play();
        harness.Driver.Paint();
        await harness.UntilAsync(() => !harness.Player.VideoSize.IsEmpty && harness.Player.Duration > TimeSpan.Zero, cancellationToken);

        await Assert.That(harness.Player.IsPlaying).IsTrue();
    }

    /// <summary>Verifies that a player with no marshalling context of its own still opens its media, reporting to the thread's current context.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Source_WithoutAMarshal_StillOpens(CancellationToken cancellationToken)
    {
        var file = await MediaFiles.WriteVideoAsync(Shades, Length, cancellationToken);
        await using var harness = new MediaPlayerHarness(new FakeMediaPlatform(false, null));
        harness.Keep(file);
        harness.Player.Marshal = null;

        harness.Player.Source = file.Path;
        await harness.UntilAsync(() => !harness.Player.VideoSize.IsEmpty && harness.Player.Duration > TimeSpan.Zero, cancellationToken);

        await Assert.That(harness.Player.Duration).IsGreaterThan(TimeSpan.Zero);
    }
}
