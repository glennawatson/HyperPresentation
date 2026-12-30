// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperCodecs;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Testing;

namespace HyperPresentation.Platform.Browser.Tests;

/// <summary>Checks the sound output of a page, and the media platform that makes it, against a stream of sound with no page.</summary>
public sealed class BrowserAudioOutputTests
{
    /// <summary>The samples a second in the tests.</summary>
    private const int Rate = 48_000;

    /// <summary>The channels in the tests.</summary>
    private const int Channels = 2;

    /// <summary>The call that opens the tests' stream.</summary>
    private const string Started = "start 48000 2";

    /// <summary>The call that waits for the stream's device to wake.</summary>
    private const string Woken = "awake";

    /// <summary>More unheard sound, in seconds, than an output has room above.</summary>
    private const double TooMuch = 0.25;

    /// <summary>Unheard sound, in seconds, an output has room above.</summary>
    private const double Little = 0.05;

    /// <summary>The most samples in a fuzzed write.</summary>
    private const int MostSamples = 64;

    /// <summary>Verifies that an output says what its page says of sound, and owns the page's stream.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task IsAvailable_IsThePages()
    {
        var page = new FakePageSound { IsAvailable = false };
        var output = new BrowserAudioOutput(page, TimeProvider.System);

        await Assert.That(output.IsAvailable).IsFalse();
        page.IsAvailable = true;
        await Assert.That(output.IsAvailable).IsTrue();
        output.Dispose();
        await Assert.That(page.IsDisposed).IsTrue();
    }

    /// <summary>Verifies that a stream that is not open takes no sound, has no delay, and asks nothing of the page.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task BeforeStart_NothingReachesThePage()
    {
        var page = new FakePageSound { Delay = 1 };
        page.Queue(TooMuch);
        using var output = new BrowserAudioOutput(page, TimeProvider.System);

        var accepted = output.Write(new float[Channels], CancellationToken.None);
        output.Flush();
        output.Close();
        await output.WaitForRoomAsync(CancellationToken.None);

        await Assert.That(accepted).IsFalse();
        await Assert.That(output.Latency).IsEqualTo(TimeSpan.Zero);
        await Assert.That(page.Calls).IsEmpty();
        await Assert.That(page.QueuedReads).IsEqualTo(0);
    }

    /// <summary>Verifies that a rate or a count of channels no stream has is refused before the page is asked.</summary>
    /// <param name="sampleRate">The samples a second.</param>
    /// <param name="channels">The channels.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(0, Channels)]
    [Arguments(-1, Channels)]
    [Arguments(Rate, 0)]
    [Arguments(Rate, -1)]
    public async Task Start_OfNoStream_IsRefused(int sampleRate, int channels)
    {
        var page = new FakePageSound();
        using var output = new BrowserAudioOutput(page, TimeProvider.System);

        await Assert.That(output.Start(sampleRate, channels)).IsFalse();
        await Assert.That(page.Calls).IsEmpty();
    }

    /// <summary>Verifies that a page that does not open its stream leaves the output closed.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Start_RefusedByThePage_StaysClosed()
    {
        var page = new FakePageSound { StartsOk = false };
        using var output = new BrowserAudioOutput(page, TimeProvider.System);

        await Assert.That(output.Start(Rate, Channels)).IsFalse();
        await Assert.That(output.Write(new float[Channels], CancellationToken.None)).IsFalse();
        await Assert.That(page.Calls).IsEquivalentTo([Started]);
    }

    /// <summary>Verifies that an open stream passes each call to the page in order, and is closed once.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Calls_ReachThePageInOrder()
    {
        var page = new FakePageSound();
        using var output = new BrowserAudioOutput(page, TimeProvider.System);
        using var stopped = new CancellationTokenSource();

        var started = output.Start(Rate, Channels);
        var accepted = output.Write(new float[MostSamples], CancellationToken.None);
        await stopped.CancelAsync();
        var dropped = output.Write(new float[MostSamples], stopped.Token);
        output.Flush();
        output.Close();
        output.Close();

        await Assert.That(started).IsTrue();
        await Assert.That(accepted).IsTrue();
        await Assert.That(dropped).IsFalse();
        await Assert.That(page.Calls).IsEquivalentTo([Started, "write 64", "flush", "close"]);
    }

    /// <summary>Verifies that the delay is what the page has queued and the device's own, and that what is not a time counts as nothing.</summary>
    /// <param name="queued">The seconds the page says are queued.</param>
    /// <param name="delay">The seconds the page says the device takes.</param>
    /// <param name="expected">The delay in seconds.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(0.5, 0.25, 0.75)]
    [Arguments(0.0, 0.0, 0.0)]
    [Arguments(-1.0, 0.25, 0.25)]
    [Arguments(double.NaN, 0.25, 0.25)]
    [Arguments(0.5, double.NaN, 0.5)]
    [Arguments(double.PositiveInfinity, 0.0, 3600.0)]
    public async Task Latency_IsWhatIsQueuedAndTheDevices(double queued, double delay, double expected)
    {
        var page = new FakePageSound { Delay = delay };
        page.Queue(queued);
        using var output = new BrowserAudioOutput(page, TimeProvider.System);
        _ = output.Start(Rate, Channels);

        await Assert.That(output.Latency).IsEqualTo(TimeSpan.FromSeconds(expected));
    }

    /// <summary>Verifies that a stream with room is not made to wait, and one with too much queued waits until the page has room.</summary>
    /// <param name="cancellationToken">Stops the wait.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task WaitForRoomAsync_WaitsWhileThePageIsFull(CancellationToken cancellationToken)
    {
        var roomy = new FakePageSound();
        roomy.Queue(Little);
        using var free = new BrowserAudioOutput(roomy, TimeProvider.System);
        _ = free.Start(Rate, Channels);
        var full = new FakePageSound();
        full.Queue(TooMuch, TooMuch, Little);
        using var held = new BrowserAudioOutput(full, TimeProvider.System);
        _ = held.Start(Rate, Channels);

        var atOnce = free.WaitForRoomAsync(cancellationToken);
        var completedAtOnce = atOnce.IsCompletedSuccessfully;
        await atOnce;
        var waited = held.WaitForRoomAsync(cancellationToken);
        var completedLater = !waited.IsCompleted;
        await waited;

        await Assert.That(completedAtOnce).IsTrue();
        await Assert.That(completedLater).IsTrue();
        await Assert.That(roomy.QueuedReads).IsEqualTo(1);
        await Assert.That(full.QueuedReads).IsEqualTo(Channels + 1);
    }

    /// <summary>Verifies that the first wait for room of a stream waits for its device to wake, once, and that a stream opened again waits again.</summary>
    /// <param name="cancellationToken">Stops the wait.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task WaitForRoomAsync_FirstOfAStream_WaitsForTheDeviceToWake(CancellationToken cancellationToken)
    {
        var waking = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var page = new FakePageSound { Awake = waking.Task };
        using var output = new BrowserAudioOutput(page, TimeProvider.System);
        _ = output.Start(Rate, Channels);

        var first = output.WaitForRoomAsync(cancellationToken);
        var heldWhileAsleep = !first.IsCompleted;
        waking.SetResult();
        await first;
        await output.WaitForRoomAsync(cancellationToken);
        _ = output.Start(Rate, Channels);
        await output.WaitForRoomAsync(cancellationToken);

        await Assert.That(heldWhileAsleep).IsTrue();
        await Assert.That(page.Calls).IsEquivalentTo([Started, Woken, Started, Woken]);
    }

    /// <summary>Verifies that a wait for a device that never wakes ends as cancelled when it is stopped.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task WaitForRoomAsync_StoppedWhileTheDeviceWakes_IsCancelled()
    {
        var page = new FakePageSound { Awake = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously).Task };
        using var output = new BrowserAudioOutput(page, TimeProvider.System);
        using var stopped = new CancellationTokenSource();
        _ = output.Start(Rate, Channels);

        var wait = output.WaitForRoomAsync(stopped.Token);
        await stopped.CancelAsync();

        await Assert.That(async () => await wait).Throws<OperationCanceledException>();
    }

    /// <summary>Verifies that a wait for room that is stopped ends as cancelled, however full the page is.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task WaitForRoomAsync_Stopped_IsCancelled()
    {
        var page = new FakePageSound();
        page.Queue(double.PositiveInfinity);
        using var output = new BrowserAudioOutput(page, TimeProvider.System);
        using var stopped = new CancellationTokenSource();
        _ = output.Start(Rate, Channels);
        await stopped.CancelAsync();

        await Assert.That(async () => await output.WaitForRoomAsync(stopped.Token)).Throws<OperationCanceledException>();
    }

    /// <summary>Verifies that the platform gives the managed decoders, no hardware decoder, and a sound output over the page's stream.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Platform_GivesManagedDecodersAndThePagesSound()
    {
        var page = new FakePageSound();
        var platform = new BrowserMediaPlatform(() => page, static _ => null, TimeProvider.System);
        var track = new MediaTrack(0, MediaTrackKind.Video, MediaCodec.MotionJpeg, 0, 0, 0, Channels, Channels, default);

        using var decoder = platform.CreateDecoder(track, out var isHardware);
        var hardware = platform.CreateHardwareDecoder(track, out var reason);
        using var output = platform.CreateAudioOutput();

        await Assert.That(decoder).IsNotNull();
        await Assert.That(isHardware).IsFalse();
        await Assert.That(hardware).IsNull();
        await Assert.That(reason).IsNotNull().And.IsNotEmpty();
        await Assert.That(output).IsTypeOf<BrowserAudioOutput>();
        await Assert.That(output!.Start(Rate, Channels)).IsTrue();
        await Assert.That(page.Calls).IsEquivalentTo([Started]);
        await Assert.That(() => platform.CreateHardwareDecoder(null!, out _)).Throws<ArgumentNullException>();
    }

    /// <summary>
    /// Verifies that a video of a codec browsers decode gets a decoder over the browser's own, either way it is asked for, and that
    /// the decoder is given the way to the managed one, which it takes when the browser says it cannot decode the video.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Platform_GivesTheBrowsersDecoderForACodecBrowsersDecode()
    {
        var pages = new List<FakePageVideo>();
        var platform = new BrowserMediaPlatform(
            static () => new FakePageSound(),
            _ =>
            {
                pages.Add(new() { IsSupported = false });
                return pages[^1];
            },
            TimeProvider.System);
        var track = new MediaTrack(0, MediaTrackKind.Video, MediaCodec.Vp8, 0, 0, 0, Channels, Channels, default);

        using var decoder = platform.CreateDecoder(track, out var isHardware);
        using var hardware = platform.CreateHardwareDecoder(track, out var reason);
        var browser = decoder as BrowserVideoDecoder;
        var managed = false;
        try
        {
            await browser!.WaitUntilReadyAsync(CancellationToken.None);
            managed = !browser.IsDecodedByBrowser;
        }
        catch (InvalidDataException)
        {
            // The codec package has no managed decoder for the codec, which the decoder found by asking for one.
            managed = true;
        }

        using (Assert.Multiple())
        {
            await Assert.That(browser).IsNotNull();
            await Assert.That(isHardware).IsTrue();
            await Assert.That(hardware).IsTypeOf<BrowserVideoDecoder>();
            await Assert.That(reason).IsNull();
            await Assert.That(pages).Count().IsEqualTo(1 + 1);
            await Assert.That(managed).IsTrue();
            await Assert.That(() => platform.CreateDecoder(null!, out _)).Throws<ArgumentNullException>();
        }
    }

    /// <summary>Verifies that a browser with no sound gives no output, and its stream is let go.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Platform_OfABrowserWithNoSound_GivesNoOutput()
    {
        var page = new FakePageSound { IsAvailable = false };
        var platform = new BrowserMediaPlatform(() => page, static _ => null, TimeProvider.System);

        await Assert.That(platform.CreateAudioOutput()).IsNull();
        await Assert.That(page.IsDisposed).IsTrue();
    }

    /// <summary>Fuzzes the output: whatever a page says of its queue and its device, the delay is a time from nothing up, and every write of an open stream reaches the page whole.</summary>
    [Test]
    [Category("Fuzz")]
    public void AnyPage_GivesADelayAndTakesEveryWrite() =>
        Gen.Select(Gen.Double, Gen.Double, Gen.Int[0, MostSamples].Array[0, Channels + Channels]).Sample(
            static (queued, delay, sizes) =>
            {
                var page = new FakePageSound { Delay = delay };
                page.Queue(queued);
                using var output = new BrowserAudioOutput(page, TimeProvider.System);
                var expected = new List<string> { Started };
                _ = output.Start(Rate, Channels);
                foreach (var size in sizes)
                {
                    _ = output.Write(new float[size], CancellationToken.None);
                    expected.Add($"write {size}");
                }

                return output.Latency >= TimeSpan.Zero && page.Calls.SequenceEqual(expected);
            },
            iter: FuzzCounts.Iterations);
}
