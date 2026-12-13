// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperCodecs;

namespace HyperPresentation.Controls.Elements;

/// <summary>The state one video playback shares between reading, decoding and presenting.</summary>
/// <param name="Decoder">The selected track's decoder.</param>
/// <param name="Track">The selected track's index in the container.</param>
/// <param name="Presentation">The destination for completed pictures.</param>
/// <param name="Clock">The playback timing and the codec used for colour conversion.</param>
[DebuggerDisplay("VideoSession: track {Track}, {Pictures.Count} pictures waiting")]
public sealed record VideoSession(VideoDecoder Decoder, int Track, VideoPresentation Presentation, VideoClock Clock)
{
    /// <summary>Gets the reusable list the decoder fills with pictures in presentation order.</summary>
    public List<VideoFrame> Pictures { get; } = [];
}
