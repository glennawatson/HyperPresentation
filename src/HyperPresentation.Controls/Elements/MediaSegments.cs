// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperCodecs;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Controls.Elements;

/// <summary>
/// Plays one stretch of a media file, from a place to its end. Three tasks work together: one reads and decodes into rings of reusable
/// slots, one shows the pictures when the clock says they are due and drops those the clock has passed, and one plays the sound, which
/// keeps the clock with what is heard. Nothing is allocated for each picture or each packet of sound once the slots are filled.
/// </summary>
public static class MediaSegments
{
    /// <summary>The longest wait before the clock is looked at again, in seconds.</summary>
    private const double LongestWait = 1;

    /// <summary>The shortest wait, in seconds, used when a picture is nearly due.</summary>
    private const double ShortestWait = 0.001;

    /// <summary>How far before the place a picture may be and still be shown, in seconds.</summary>
    private const double Early = 0.001;

    /// <summary>Plays from a place to the end, or shows the picture at the place, or just stops there.</summary>
    /// <param name="streams">The open media.</param>
    /// <param name="request">Where to be and whether to play on.</param>
    /// <param name="controls">What the user can change while it plays.</param>
    /// <param name="mailbox">Where the place and the state are left.</param>
    /// <param name="cancellationToken">Stops the stretch; a seek or a pause cancels it.</param>
    /// <returns><see langword="true"/> when the media played or was shown to its end; <see langword="false"/> when the request asked only to stop.</returns>
    public static async Task<bool> RunAsync(MediaStreams streams, MediaRequest request, MediaControls controls, MediaMailbox mailbox, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        streams.Rewind(request.Position);
        if (!request.Play && !request.Preview)
        {
            mailbox.Waiting(false);
            mailbox.Moved(request.Position);
            return false;
        }

        mailbox.Waiting(true);
        using var work = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        var token = work.Token;
        var show = streams.Video is null ? Task.CompletedTask : ShowAsync(streams, request, mailbox, token);
        var hear = request.Play && streams.Sound is not null ? Task.Run(() => HearAsync(streams, controls, mailbox, token), CancellationToken.None) : Task.CompletedTask;
        var reading = ReadAsync(streams, request, token);
        await reading.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        if (!reading.IsCompletedSuccessfully)
        {
            await work.CancelAsync().ConfigureAwait(false);
            await SettleAsync(show, hear).ConfigureAwait(false);
        }

        streams.Pictures.Complete();
        streams.Sounds.Complete();

        // Awaiting the finished read again gives its own exception when it failed.
        await reading.ConfigureAwait(false);
        await show.ConfigureAwait(false);
        await hear.ConfigureAwait(false);
        mailbox.Waiting(false);
        return true;
    }

    /// <summary>Waits for the two consumers to end, ignoring that they were cancelled.</summary>
    /// <param name="show">The task that shows pictures.</param>
    /// <param name="hear">The task that plays sound.</param>
    /// <returns>A task that completes when both have ended.</returns>
    private static async Task SettleAsync(Task show, Task hear)
    {
        // The consumers end by cancellation when the reader fails or is stopped; the reader's own exception is the one that matters.
        await Task.WhenAll(show, hear).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
    }

    /// <summary>Reads packets in file order and decodes the ones for the chosen tracks into the rings.</summary>
    /// <param name="streams">The open media.</param>
    /// <param name="request">Where to be and whether to play on.</param>
    /// <param name="cancellationToken">Stops reading.</param>
    /// <returns>A task that completes at the end of the file, or after the picture of a preview.</returns>
    private static async Task ReadAsync(MediaStreams streams, MediaRequest request, CancellationToken cancellationToken)
    {
        var packet = new MediaPacket();
        var sound = new PcmBuffer();
        var pictures = new List<VideoFrame>();

        // A decoder the system runs on its own time is waited on, which is also what gives a host's one thread back to it.
        var deferred = streams.Video as IDeferredVideoDecoder;
        while (streams.Container.ReadPacket(packet))
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (packet.Track == streams.VideoTrack && streams.Video is { } video)
            {
                await ReadyAsync(deferred, cancellationToken).ConfigureAwait(false);
                video.Decode(packet, pictures);
                if (!await QueueAsync(streams, request, pictures, cancellationToken).ConfigureAwait(false))
                {
                    return;
                }
            }
            else if (packet.Track == streams.SoundTrack && request.Play && streams.Sound is { } decoder)
            {
                await QueueSoundAsync(streams, decoder, packet, sound, request.Position, cancellationToken).ConfigureAwait(false);
            }
        }

        if (streams.Video is not { } rest)
        {
            return;
        }

        await FinishedAsync(deferred, cancellationToken).ConfigureAwait(false);
        rest.Flush(pictures);
        _ = await QueueAsync(streams, request, pictures, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>Waits until a decoder whose pictures arrive later can take another packet. A decoder that answers at once is not waited on.</summary>
    /// <param name="deferred">The decoder, or <see langword="null"/> for one that answers at once.</param>
    /// <param name="cancellationToken">Cancels the wait.</param>
    /// <returns>A task that completes when a packet may be given.</returns>
    private static ValueTask ReadyAsync(IDeferredVideoDecoder? deferred, CancellationToken cancellationToken) =>
        deferred is null ? ValueTask.CompletedTask : deferred.WaitUntilReadyAsync(cancellationToken);

    /// <summary>Waits, at the end of the video, for the pictures still on their way from a decoder whose pictures arrive later.</summary>
    /// <param name="deferred">The decoder, or <see langword="null"/> for one that answers at once.</param>
    /// <param name="cancellationToken">Cancels the wait.</param>
    /// <returns>A task that completes when no picture is on its way.</returns>
    private static ValueTask FinishedAsync(IDeferredVideoDecoder? deferred, CancellationToken cancellationToken) =>
        deferred is null ? ValueTask.CompletedTask : deferred.WaitUntilFinishedAsync(cancellationToken);

    /// <summary>Converts decoded pictures into free slots and marks them ready, skipping the ones before the place, then gives the pictures back to the decoder.</summary>
    /// <param name="streams">The open media.</param>
    /// <param name="request">Where to be and whether to play on.</param>
    /// <param name="pictures">The pictures the decoder just gave, in the order they are shown; emptied here.</param>
    /// <param name="cancellationToken">Stops the wait for a free slot.</param>
    /// <returns><see langword="false"/> when reading can stop: a preview has its picture.</returns>
    private static async Task<bool> QueueAsync(MediaStreams streams, MediaRequest request, List<VideoFrame> pictures, CancellationToken cancellationToken)
    {
        var video = streams.Video!;
        var more = true;
        foreach (var picture in pictures)
        {
            // A picture with no time of its own is shown with the one before it.
            var time = double.IsFinite(picture.Time) ? picture.Time : streams.LastTime;
            streams.LastTime = time;
            if (more && time >= request.Position - Early)
            {
                var index = await streams.Pictures.RentAsync(cancellationToken).ConfigureAwait(false);
                streams.Pictures.Slots[index].Fill(picture, streams.Codec, video as IDeferredVideoDecoder, time, cancellationToken);
                streams.Pictures.Publish(index);
                more = request.Play;
            }

            video.Recycle(picture);
        }

        pictures.Clear();
        return more;
    }

    /// <summary>Decodes a packet of sound into a free slot and marks it ready, unless it ends before the place.</summary>
    /// <param name="streams">The open media.</param>
    /// <param name="decoder">The sound decoder.</param>
    /// <param name="packet">The packet.</param>
    /// <param name="buffer">The buffer the decoder fills, emptied here.</param>
    /// <param name="start">The place the stretch starts at, in seconds.</param>
    /// <param name="cancellationToken">Stops the wait for a free slot.</param>
    /// <returns>A task that completes once the sound is queued.</returns>
    private static async Task QueueSoundAsync(MediaStreams streams, AudioDecoder decoder, MediaPacket packet, PcmBuffer buffer, double start, CancellationToken cancellationToken)
    {
        decoder.Decode(packet, buffer);
        if (packet.Duration <= 0 || packet.Time + packet.Duration >= start)
        {
            var index = await streams.Sounds.RentAsync(cancellationToken).ConfigureAwait(false);
            streams.Sounds.Slots[index].Fill(buffer.Samples, packet.Time);
            streams.Sounds.Publish(index);
        }

        buffer.Clear();
    }

    /// <summary>Shows each picture when the clock reaches its time, dropping one when the next is already due.</summary>
    /// <param name="streams">The open media.</param>
    /// <param name="request">Where to be and whether to play on.</param>
    /// <param name="mailbox">Where the place and the state are left.</param>
    /// <param name="cancellationToken">Stops showing.</param>
    /// <returns>A task that completes when the last picture was shown.</returns>
    private static async Task ShowAsync(MediaStreams streams, MediaRequest request, MediaMailbox mailbox, CancellationToken cancellationToken)
    {
        var ring = streams.Pictures;
        while (await ring.WaitReadyAsync(cancellationToken).ConfigureAwait(false))
        {
            while (ring.TryTake(out var index))
            {
                await ShowOneAsync(streams, request, mailbox, index, cancellationToken).ConfigureAwait(false);
            }
        }
    }

    /// <summary>Shows one picture when the clock reaches its time, unless the next picture is already due.</summary>
    /// <param name="streams">The open media.</param>
    /// <param name="request">Where to be and whether to play on.</param>
    /// <param name="mailbox">Where the place and the state are left.</param>
    /// <param name="index">The number of the slot holding the picture, which is released here.</param>
    /// <param name="cancellationToken">Stops showing.</param>
    /// <returns>A task that completes once the picture is shown or dropped.</returns>
    private static async Task ShowOneAsync(MediaStreams streams, MediaRequest request, MediaMailbox mailbox, int index, CancellationToken cancellationToken)
    {
        var ring = streams.Pictures;
        var slot = ring.Slots[index];
        if (request.Play)
        {
            _ = streams.Clock.Start();
            await WaitUntilAsync(streams, slot.Time, cancellationToken).ConfigureAwait(false);
            if (ring.TryPeek(out var next) && ring.Slots[next].Time <= streams.Clock.Position)
            {
                ring.Release(index);
                return;
            }
        }

        slot.Show(streams.Presentation);
        var size = new SurfaceSize(slot.Width, slot.Height);
        ring.Release(index);
        if (size != streams.Shown)
        {
            streams.Shown = size;
            mailbox.Resized();
        }

        mailbox.Waiting(false);
        mailbox.Moved(request.Play ? streams.Clock.Position : slot.Time);
    }

    /// <summary>Waits until the clock reaches a place.</summary>
    /// <param name="streams">The open media.</param>
    /// <param name="seconds">The place in seconds.</param>
    /// <param name="cancellationToken">Cancels the wait.</param>
    /// <returns>A task that completes when the clock is at or past the place.</returns>
    private static async Task WaitUntilAsync(MediaStreams streams, double seconds, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var remaining = seconds - streams.Clock.Position;
        while (remaining > 0)
        {
            await Task.Delay(TimeSpan.FromSeconds(Math.Clamp(remaining, ShortestWait, LongestWait)), streams.Settings.Time, cancellationToken).ConfigureAwait(false);
            remaining = seconds - streams.Clock.Position;
        }
    }

    /// <summary>Plays the sound slots in order and keeps the clock with what is heard.</summary>
    /// <param name="streams">The open media.</param>
    /// <param name="controls">What the user can change while it plays.</param>
    /// <param name="mailbox">Where the place is left when there are no pictures to leave it.</param>
    /// <param name="cancellationToken">Stops playing.</param>
    /// <returns>A task that completes when the last of the sound has been heard.</returns>
    private static async Task HearAsync(MediaStreams streams, MediaControls controls, MediaMailbox mailbox, CancellationToken cancellationToken)
    {
        var ring = streams.Sounds;
        var output = streams.Output!;
        var rate = streams.Sound!.SampleRate;
        var channels = streams.Sound.Channels;
        var written = 0L;
        var origin = 0.0;
        while (await ring.WaitReadyAsync(cancellationToken).ConfigureAwait(false))
        {
            while (ring.TryTake(out var index))
            {
                // An output that cannot hold the thread in its write holds the reader back here instead.
                await output.WaitForRoomAsync(cancellationToken).ConfigureAwait(false);
                var slot = ring.Slots[index];
                origin = written == 0 ? slot.Time : origin;
                slot.Scale(controls.Gain);

                // The device waits here until it has room, which is what keeps the reader only a fraction of a second ahead.
                var accepted = output.Write(slot.Samples, cancellationToken);
                written += slot.Count / channels;
                ring.Release(index);
                cancellationToken.ThrowIfCancellationRequested();
                if (!accepted)
                {
                    continue;
                }

                Follow(streams, mailbox, origin + ((double)written / rate) - output.Latency.TotalSeconds);
            }
        }

        await Task.Delay(output.Latency, streams.Settings.Time, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>Moves the clock to what is heard, starting it first when there are no pictures to start it.</summary>
    /// <param name="streams">The open media.</param>
    /// <param name="mailbox">Where the place is left when there are no pictures to leave it.</param>
    /// <param name="heard">The place in the media of the sound being heard, in seconds.</param>
    private static void Follow(MediaStreams streams, MediaMailbox mailbox, double heard)
    {
        if (streams.Video is not null)
        {
            streams.Clock.Correct(heard);
            return;
        }

        _ = streams.Clock.Start();
        streams.Clock.Correct(heard);
        mailbox.Waiting(false);
        mailbox.Moved(streams.Clock.Position);
    }
}
