// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Rendering.Metal.Interop;

/// <summary>Metal's <c>MTLStorageMode</c>: where a resource's memory lives. The values are Apple's, checked by the macOS tests against the SDK's header values.</summary>
public enum MetalStorageMode
{
    /// <summary>Memory the CPU and the GPU share.</summary>
    Shared = 0,

    /// <summary>A CPU copy and a GPU copy, kept in step by synchronize calls.</summary>
    Managed = 1,

    /// <summary>Memory only the GPU reaches.</summary>
    Private = 2,
}
