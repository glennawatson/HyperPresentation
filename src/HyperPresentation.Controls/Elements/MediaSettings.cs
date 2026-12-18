// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Elements;

/// <summary>How one playback is set up.</summary>
/// <param name="Platform">What the system offers: hardware decoders and sound.</param>
/// <param name="Acceleration">The acceleration the user asked for.</param>
/// <param name="GpuWindow">Whether the window draws through a GPU render backend.</param>
/// <param name="Sound">Whether to play the sound of the media.</param>
/// <param name="Time">The source of the monotonic time and of delays.</param>
[DebuggerDisplay("MediaSettings: {Acceleration}, sound {Sound}")]
public sealed record MediaSettings(IMediaPlatform Platform, Acceleration Acceleration, bool GpuWindow, bool Sound, TimeProvider Time);
