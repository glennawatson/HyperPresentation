// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Rendering.Metal.Interop;

/// <summary>Metal's <c>MTLLoadAction</c>: what a render pass starts from. The values are Apple's, checked by the macOS tests against the SDK's header values.</summary>
public enum MetalLoadAction
{
    /// <summary>Whatever the target holds, which the pass overwrites.</summary>
    DontCare = 0,

    /// <summary>What the target holds.</summary>
    Load = 1,

    /// <summary>The clear colour.</summary>
    Clear = 2,
}
