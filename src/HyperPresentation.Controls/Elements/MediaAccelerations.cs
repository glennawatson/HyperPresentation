// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperCodecs;

namespace HyperPresentation.Controls.Elements;

/// <summary>Picks the decoder for a video track from the acceleration the user asked for, what the system has and what the window draws with.</summary>
public static class MediaAccelerations
{
    /// <summary>Why a request for the GPU ran on the CPU when the window draws on the CPU.</summary>
    private const string CpuWindow = "The window draws on the CPU, so there is no GPU to show the pictures on.";

    /// <summary>Picks a decoder.</summary>
    /// <param name="track">The picture track.</param>
    /// <param name="platform">What the system offers.</param>
    /// <param name="requested">The acceleration the user asked for.</param>
    /// <param name="gpuWindow">Whether the window draws through a GPU render backend.</param>
    /// <returns>The choice; its decoder is <see langword="null"/> when no decoder reads the track.</returns>
    public static AccelerationChoice Choose(MediaTrack track, IMediaPlatform platform, Acceleration requested, bool gpuWindow)
    {
        ArgumentNullException.ThrowIfNull(platform);
        return requested switch
        {
            Acceleration.Cpu => new(Acceleration.Cpu, VideoDecoders.Create(track), string.Empty),
            Acceleration.Gpu => ChooseGpu(track, platform, gpuWindow),
            _ => ChooseAuto(track, platform, gpuWindow),
        };
    }

    /// <summary>Picks the system's own choice of decoder, and says the path is the GPU only when that decoder is hardware and the window draws on the GPU.</summary>
    /// <param name="track">The picture track.</param>
    /// <param name="platform">What the system offers.</param>
    /// <param name="gpuWindow">Whether the window draws through a GPU render backend.</param>
    /// <returns>The choice.</returns>
    private static AccelerationChoice ChooseAuto(MediaTrack track, IMediaPlatform platform, bool gpuWindow)
    {
        var decoder = platform.CreateDecoder(track, out var hardware);
        return new(hardware && gpuWindow ? Acceleration.Gpu : Acceleration.Cpu, decoder, string.Empty);
    }

    /// <summary>Picks the hardware decoder, or the managed one with the reason when the GPU path is not there.</summary>
    /// <param name="track">The picture track.</param>
    /// <param name="platform">What the system offers.</param>
    /// <param name="gpuWindow">Whether the window draws through a GPU render backend.</param>
    /// <returns>The choice.</returns>
    private static AccelerationChoice ChooseGpu(MediaTrack track, IMediaPlatform platform, bool gpuWindow)
    {
        if (!gpuWindow)
        {
            return new(Acceleration.Cpu, VideoDecoders.Create(track), CpuWindow);
        }

        var hardware = platform.CreateHardwareDecoder(track, out var reason);
        return hardware is null
            ? new(Acceleration.Cpu, VideoDecoders.Create(track), string.IsNullOrEmpty(reason) ? "The system has no hardware decoder for this video." : reason)
            : new(Acceleration.Gpu, hardware, string.Empty);
    }
}
