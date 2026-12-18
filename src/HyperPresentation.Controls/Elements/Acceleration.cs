// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Elements;

/// <summary>Where a video's pictures are decoded and shown.</summary>
public enum Acceleration
{
    /// <summary>
    /// Follow the rest of the toolkit: the decoder the system offers for the video (hardware first for large pictures, the managed
    /// decoder for small ones), shown through the window's own render backend. This is the default.
    /// </summary>
    Auto = 0,

    /// <summary>The hardware decoder, shown through a GPU render backend. Without either, the video plays in <see cref="Cpu"/> mode.</summary>
    Gpu = 1,

    /// <summary>The managed decoders of HyperCodecs, with the colour conversion done on the CPU.</summary>
    Cpu = 2,
}
