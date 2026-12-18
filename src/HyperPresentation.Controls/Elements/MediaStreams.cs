// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;
using HyperCodecs;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Controls.Elements;

/// <summary>An opened media file with the decoders, sound output, clock and slot rings one playback uses. It lives from open to dispose.
/// </summary>
[DebuggerDisplay("MediaStreams: video {VideoTrack}, sound {SoundTrack}, {Mode}")]
public sealed class MediaStreams : IDisposable
{
    /// <summary>The pictures decoded ahead of the one shown.</summary>
    private const int PictureSlots = 6;

    /// <summary>The packets of sound decoded ahead of the one played.</summary>
    private const int SoundSlots = 12;

    /// <summary>Whether the container has been read, so the next run must seek back to read it again.</summary>
    private bool _read;

    /// <summary>Initializes a new instance of the <see cref="MediaStreams"/> class.</summary>
    /// <param name="container">The open file.</param>
    /// <param name="settings">How the playback is set up.</param>
    /// <param name="presentation">Where pictures go.</param>
    /// <param name="clock">The clock the playback follows.</param>
    private MediaStreams(MediaContainer container, MediaSettings settings, VideoPresentation presentation, MediaClock clock)
    {
        Container = container;
        Settings = settings;
        Presentation = presentation;
        Clock = clock;
    }

    /// <summary>Gets the open file.</summary>
    public MediaContainer Container { get; }

    /// <summary>Gets how the playback is set up.</summary>
    public MediaSettings Settings { get; }

    /// <summary>Gets where pictures go.</summary>
    public VideoPresentation Presentation { get; }

    /// <summary>Gets the clock the playback follows.</summary>
    public MediaClock Clock { get; }

    /// <summary>Gets the picture decoder, or <see langword="null"/> when the file has no picture track that is decoded.</summary>
    public VideoDecoder? Video { get; private set; }

    /// <summary>Gets the number of the picture track, or -1.</summary>
    public int VideoTrack { get; private set; } = -1;

    /// <summary>Gets the codec of the picture track.</summary>
    public MediaCodec Codec { get; private set; }

    /// <summary>Gets the sound decoder, or <see langword="null"/> when no sound plays.</summary>
    public AudioDecoder? Sound { get; private set; }

    /// <summary>Gets the number of the sound track, or -1.</summary>
    public int SoundTrack { get; private set; } = -1;

    /// <summary>Gets the sound output, or <see langword="null"/> when no sound plays.</summary>
    public IAudioOutput? Output { get; private set; }

    /// <summary>Gets the acceleration in use.</summary>
    public Acceleration Mode { get; private set; } = Acceleration.Cpu;

    /// <summary>Gets why the acceleration is not the one asked for, or empty.</summary>
    public string Reason { get; private set; } = string.Empty;

    /// <summary>Gets or sets the size of the last picture shown, so a change of size is told once.</summary>
    public SurfaceSize Shown { get; set; }

    /// <summary>Gets or sets the time of the last picture queued, which a picture with no time of its own takes.</summary>
    public double LastTime { get; set; }

    /// <summary>Gets the pictures between the decoder and the screen.</summary>
    public MediaRing<MediaPictureSlot> Pictures { get; } = new(PictureSlots);

    /// <summary>Gets the sound between the decoder and the output.</summary>
    public MediaRing<MediaSoundSlot> Sounds { get; } = new(SoundSlots);

    /// <summary>Gets what opening found.</summary>
    public MediaInfo Info => new(Container.Duration, Mode, Reason, Video is not null, Output is not null);

    /// <summary>Opens a file by its path.</summary>
    /// <param name="path">The file.</param>
    /// <param name="settings">How the playback is set up.</param>
    /// <param name="presentation">Where pictures go.</param>
    /// <param name="clock">The clock the playback follows.</param>
    /// <returns>The streams, owned by the caller.</returns>
    /// <exception cref="NotSupportedException">HyperCodecs reads no picture or sound track of the file.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static MediaStreams Open(string path, MediaSettings settings, VideoPresentation presentation, MediaClock clock) =>
        Open(MediaContainers.Open(path), settings, presentation, clock);

    /// <summary>Opens a file from a stream.</summary>
    /// <param name="stream">The file, which can seek; the streams own it.</param>
    /// <param name="settings">How the playback is set up.</param>
    /// <param name="presentation">Where pictures go.</param>
    /// <param name="clock">The clock the playback follows.</param>
    /// <returns>The streams, owned by the caller.</returns>
    /// <exception cref="NotSupportedException">HyperCodecs reads no picture or sound track of the file.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static MediaStreams Open(Stream stream, MediaSettings settings, VideoPresentation presentation, MediaClock clock) =>
        Open(MediaContainers.Open(stream), settings, presentation, clock);

    /// <summary>Picks the tracks and makes their decoders.</summary>
    /// <param name="container">The open file, or <see langword="null"/> when no container reads it.</param>
    /// <param name="settings">How the playback is set up.</param>
    /// <param name="presentation">Where pictures go.</param>
    /// <param name="clock">The clock the playback follows.</param>
    /// <returns>The streams, owned by the caller.</returns>
    /// <exception cref="NotSupportedException">No container reads the file, or HyperCodecs reads no picture or sound track of it.</exception>
    public static MediaStreams Open(MediaContainer? container, MediaSettings settings, VideoPresentation presentation, MediaClock clock)
    {
        if (container is null)
        {
            throw new NotSupportedException("HyperCodecs cannot open this media format.");
        }

        var streams = new MediaStreams(container, settings, presentation, clock);
        try
        {
            streams.PickVideo();
            streams.PickSound();
            if (streams.Video is null && streams.Sound is null)
            {
                throw new NotSupportedException("HyperCodecs cannot decode any of this media's tracks.");
            }

            return streams;
        }
        catch
        {
            streams.Dispose();
            throw;
        }
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        Video?.Dispose();
        Sound?.Dispose();
        Output?.Close();
        Output?.Dispose();
        Container.Dispose();
        foreach (var slot in Pictures.Slots)
        {
            slot.Release();
        }
    }

    /// <summary>Gets the place back at a time: seeks the file, forgets what the decoders kept, drops sound not yet heard, and holds the clock.</summary>
    /// <param name="seconds">The place in seconds.</param>
    public void Rewind(double seconds)
    {
        if (_read || seconds > 0)
        {
            _ = Container.Seek(TimeSpan.FromSeconds(seconds));
        }

        _read = true;
        LastTime = seconds;
        Video?.Reset();
        Sound?.Reset();
        Output?.Flush();
        Clock.Hold(seconds);
        Pictures.Restart();
        Sounds.Restart();
    }

    /// <summary>Takes the first picture track that has a decoder.</summary>
    private void PickVideo()
    {
        var tracks = Container.Tracks;
        for (var index = 0; index < tracks.Count; index++)
        {
            var track = tracks[index];
            if (track.Kind != MediaTrackKind.Video)
            {
                continue;
            }

            var choice = MediaAccelerations.Choose(track, Settings.Platform, Settings.Acceleration, Settings.GpuWindow);
            if (choice.Decoder is null)
            {
                continue;
            }

            Video = choice.Decoder;
            VideoTrack = track.Index;
            Codec = track.Codec;
            Mode = choice.Mode;
            Reason = choice.Reason;
            return;
        }
    }

    /// <summary>Takes the first sound track that has a decoder, when sound is wanted and the system has an output that starts.</summary>
    private void PickSound()
    {
        if (!Settings.Sound)
        {
            return;
        }

        var tracks = Container.Tracks;
        for (var index = 0; index < tracks.Count; index++)
        {
            var track = tracks[index];
            if (track.Kind != MediaTrackKind.Audio || AudioDecoders.Create(track) is not { } decoder)
            {
                continue;
            }

            var output = Settings.Platform.CreateAudioOutput();
            if (output is { IsAvailable: true } && output.Start(decoder.SampleRate, decoder.Channels))
            {
                Sound = decoder;
                SoundTrack = track.Index;
                Output = output;
                return;
            }

            output?.Dispose();
            decoder.Dispose();
            return;
        }
    }
}
