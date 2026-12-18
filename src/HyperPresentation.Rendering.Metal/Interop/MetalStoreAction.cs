// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Rendering.Metal.Interop;

/// <summary>Metal's <c>MTLStoreAction</c>: what a render pass leaves. The values are Apple's, checked by the macOS tests against the SDK's header values.</summary>
public enum MetalStoreAction
{
    /// <summary>Nothing that is kept.</summary>
    DontCare = 0,

    /// <summary>What it drew.</summary>
    Store = 1,
}
