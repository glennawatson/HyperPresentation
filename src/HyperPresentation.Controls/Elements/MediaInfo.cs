// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Elements;

/// <summary>What opening a media file found.</summary>
/// <param name="Duration">How long it plays, or zero when the file does not say.</param>
/// <param name="Mode">The acceleration in use.</param>
/// <param name="Reason">Why the acceleration is not the one asked for, or empty.</param>
/// <param name="HasVideo">Whether it has a picture track that is decoded.</param>
/// <param name="HasSound">Whether its sound plays: it has a sound track that is decoded and the system has a sound output.</param>
[DebuggerDisplay("MediaInfo: {Duration}, {Mode}, video {HasVideo}, sound {HasSound}")]
public sealed record MediaInfo(TimeSpan Duration, Acceleration Mode, string Reason, bool HasVideo, bool HasSound);
