// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;

namespace HyperPresentation.Platform.Linux.X11;

/// <summary>Counts the units of an X11 property.</summary>
internal static class X11PropertyUnits
{
    /// <summary>Picks the longest request the server takes, in units of four bytes.</summary>
    /// <param name="extended">The length with big requests, or 0 when the server has none.</param>
    /// <param name="core">The length every server takes.</param>
    /// <returns>The units.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static long Units(long extended, long core) => extended > 0 ? extended : core;
}
