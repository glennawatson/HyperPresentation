// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.Versioning;

namespace HyperPresentation.Platform.Windows.Accessibility.Uia;

/// <summary>The two ends of a text range.</summary>
[SupportedOSPlatform("windows")]
public enum TextPatternRangeEndpoint
{
    /// <summary>The start.</summary>
    Start = 0,

    /// <summary>The end.</summary>
    End = 1,
}
