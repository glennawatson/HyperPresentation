// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Text.Fonts;

/// <summary>The 'cmap' subtable formats <see cref="TrueTypeCmap"/> reads.</summary>
public enum CmapFormat
{
    /// <summary>The byte encoding table format.</summary>
    Byte = 0,

    /// <summary>The segment mapping to delta values format.</summary>
    Segment = 4,

    /// <summary>The trimmed table mapping format.</summary>
    Trimmed = 6,

    /// <summary>The segmented coverage format.</summary>
    Coverage = 12,

    /// <summary>The many-to-one range mapping format.</summary>
    ManyToOne = 13,
}
