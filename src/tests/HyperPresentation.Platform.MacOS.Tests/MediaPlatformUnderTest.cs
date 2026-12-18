// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;

namespace HyperPresentation.Platform.Media.Tests;

/// <summary>The media platform the shared media platform tests check when they run on a Mac.</summary>
internal static class MediaPlatformUnderTest
{
    /// <summary>Makes the media platform macOS uses: VideoToolbox decoding and Audio Toolbox sound through HyperCodecs.Platform.Mac.</summary>
    /// <returns>The platform.</returns>
    internal static IMediaPlatform Create() => PlatformHost.CreateMedia();
}
