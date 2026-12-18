// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Icons;

/// <summary>How the bake of one icon went.</summary>
public enum BakeStatus
{
    /// <summary>The icon was baked and the manifest carries its bytes.</summary>
    Baked = 0,

    /// <summary>The source file is not there.</summary>
    Missing = 1,

    /// <summary>The source file has no bytes.</summary>
    Empty = 2,

    /// <summary>No codec can read the source, or it is damaged.</summary>
    Undecodable = 3,

    /// <summary>The source reads, but the declaration cannot be baked from it, such as a size that is not valid.</summary>
    Refused = 4,
}
