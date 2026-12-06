// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Text;

/// <summary>The kinds of face interface text is drawn in.</summary>
public enum TextFamily
{
    /// <summary>A sans serif face: Arimo, metric-compatible with Arial and Helvetica.</summary>
    Sans = 0,

    /// <summary>A serif face for long reading: Tinos, metric-compatible with Times New Roman.</summary>
    Serif = 1,

    /// <summary>A fixed-pitch face for code and numbers that line up: Cousine, metric-compatible with Courier New.</summary>
    Mono = 2,
}
