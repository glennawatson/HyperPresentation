// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.BrowserRun;

/// <summary>What came of playing a media file to its end in the page.</summary>
/// <param name="Told">Everything the player was told.</param>
/// <param name="Info">What the file opened as, or <see langword="null"/> when it did not open.</param>
/// <param name="Error">Why the play failed, or empty.</param>
/// <param name="Size">The size of the pictures shown.</param>
/// <param name="FramesAsked">How many times a shown picture asked the window for a frame.</param>
/// <param name="Elapsed">How long the play took.</param>
internal sealed record PlayedMedia(MediaEvents Told, MediaInfo? Info, string Error, SurfaceSize Size, int FramesAsked, TimeSpan Elapsed);
