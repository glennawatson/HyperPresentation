// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Core.Accessibility;

namespace HyperPresentation.Platform.Windows.Accessibility.Uia;

/// <summary>Finds an end of a text range.</summary>
internal static class UiaTextEndpoints
{
    /// <summary>Gets the offset of one end of a range.</summary>
    /// <param name="range">The range.</param>
    /// <param name="endpoint">The end.</param>
    /// <returns>The offset.</returns>
    internal static int Endpoint(TextSpan range, TextPatternRangeEndpoint endpoint) => endpoint == TextPatternRangeEndpoint.Start ? range.Start : range.End;
}
