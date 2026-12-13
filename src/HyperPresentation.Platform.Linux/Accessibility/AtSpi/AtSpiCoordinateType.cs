// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Platform.Linux.Accessibility.AtSpi;

/// <summary>The spaces a screen reader may ask for coordinates in, with the numbers AT-SPI sends for them.</summary>
public enum AtSpiCoordinateType : uint
{
    /// <summary>From the top left corner of the whole screen.</summary>
    Screen = 0,

    /// <summary>From the top left corner of the element's top level window.</summary>
    Window = 1,

    /// <summary>From the top left corner of the element's parent.</summary>
    Parent = 2,
}
