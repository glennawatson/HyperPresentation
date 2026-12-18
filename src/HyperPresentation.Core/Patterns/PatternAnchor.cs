// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Core.Patterns;

/// <summary>The places an anchor holds at.</summary>
public enum PatternAnchor
{
    /// <summary>The start of the text: <c>^</c> and <c>\A</c>.</summary>
    Start = 0,

    /// <summary>The end of the text, or before a line feed that ends it: <c>$</c> and <c>\Z</c>.</summary>
    End = 1,

    /// <summary>The very end of the text: <c>\z</c>.</summary>
    VeryEnd = 2,

    /// <summary>Between a word character and another: <c>\b</c>.</summary>
    Boundary = 3,

    /// <summary>Anywhere else: <c>\B</c>.</summary>
    NotBoundary = 4,
}
