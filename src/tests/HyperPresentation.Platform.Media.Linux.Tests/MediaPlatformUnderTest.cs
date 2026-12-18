// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Platform.Linux;

namespace HyperPresentation.Platform.Media.Tests;

/// <summary>The media platform the shared media platform tests of this project check.</summary>
internal static class MediaPlatformUnderTest
{
    /// <summary>Makes the media platform Linux uses.</summary>
    /// <returns>The platform.</returns>
    internal static IMediaPlatform Create() => new LinuxMediaPlatform();
}
