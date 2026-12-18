// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperCodecs;

namespace HyperPresentation.Controls.Elements;

/// <summary>The decoder picked for a video track and the acceleration it gives.</summary>
/// <param name="Mode">The acceleration in use: <see cref="Acceleration.Gpu"/> or <see cref="Acceleration.Cpu"/>.</param>
/// <param name="Decoder">The decoder, owned by whoever takes it, or <see langword="null"/> when none reads the track.</param>
/// <param name="Reason">Why the mode is not the one asked for, or empty.</param>
[DebuggerDisplay("AccelerationChoice: {Mode} {Reason}")]
public sealed record AccelerationChoice(Acceleration Mode, VideoDecoder? Decoder, string Reason);
