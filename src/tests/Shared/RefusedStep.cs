// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Windowing.Tests;

/// <summary>A step of making a shared GPU image that a test has the GPU refuse.</summary>
public enum RefusedStep
{
    /// <summary>Creating the image.</summary>
    CreateImage = 0,

    /// <summary>Allocating its memory.</summary>
    Allocate = 1,

    /// <summary>Backing the image with the memory.</summary>
    BindImageMemory = 2,

    /// <summary>Sharing the memory as a descriptor.</summary>
    GetMemoryFd = 3,
}
