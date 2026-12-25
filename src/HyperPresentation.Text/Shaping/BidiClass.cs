// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Text.Shaping;

/// <summary>The bidirectional type of a character (Unicode Standard Annex #9, table 4).</summary>
public enum BidiClass
{
    /// <summary>Left-to-right letter.</summary>
    L = 0,

    /// <summary>Right-to-left letter.</summary>
    R = 1,

    /// <summary>Arabic letter.</summary>
    AL = 2,

    /// <summary>European digit.</summary>
    EN = 3,

    /// <summary>European number separator.</summary>
    ES = 4,

    /// <summary>European number terminator.</summary>
    ET = 5,

    /// <summary>Arabic digit.</summary>
    AN = 6,

    /// <summary>Common number separator.</summary>
    CS = 7,

    /// <summary>Non-spacing mark.</summary>
    NSM = 8,

    /// <summary>Boundary neutral, such as a joiner.</summary>
    BN = 9,

    /// <summary>Paragraph separator.</summary>
    B = 10,

    /// <summary>Segment separator.</summary>
    S = 11,

    /// <summary>White space.</summary>
    WS = 12,

    /// <summary>Other neutral.</summary>
    ON = 13,

    /// <summary>Left-to-right embedding: the text up to the next <see cref="PDF"/> is set one level deeper, reading left to right.</summary>
    LRE = 14,

    /// <summary>Right-to-left embedding.</summary>
    RLE = 15,

    /// <summary>Left-to-right override: the text up to the next <see cref="PDF"/> all reads left to right, whatever its letters.</summary>
    LRO = 16,

    /// <summary>Right-to-left override.</summary>
    RLO = 17,

    /// <summary>Pop directional format: ends the last embedding or override.</summary>
    PDF = 18,

    /// <summary>Left-to-right isolate: the text up to the matching <see cref="PDI"/> is set apart from the text around it.</summary>
    LRI = 19,

    /// <summary>Right-to-left isolate.</summary>
    RLI = 20,

    /// <summary>First strong isolate: an isolate that reads the way its own first letter does.</summary>
    FSI = 21,

    /// <summary>Pop directional isolate: ends the last isolate.</summary>
    PDI = 22,
}
