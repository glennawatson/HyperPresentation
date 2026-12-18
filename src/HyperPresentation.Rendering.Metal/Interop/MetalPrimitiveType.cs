// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Rendering.Metal.Interop;

/// <summary>Metal's <c>MTLPrimitiveType</c> values this backend uses. The values are Apple's, checked by the macOS tests against the SDK's header values.</summary>
public enum MetalPrimitiveType
{
    /// <summary>Each vertex is a point.</summary>
    Point = 0,

    /// <summary>Each three vertices make a triangle.</summary>
    Triangle = 3,
}
