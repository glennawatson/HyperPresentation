// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Testing.Cocoa;

/// <summary>Where a resource lives. The values are Apple's, from the SDK's headers.</summary>
internal enum MtlStorageMode : long
{
    /// <summary><c>Shared</c>.</summary>
    Shared = 0,

    /// <summary><c>Managed</c>.</summary>
    Managed = 1,

    /// <summary><c>Private</c>.</summary>
    Private = 2,
}
