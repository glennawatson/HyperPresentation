// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Core.Accessibility;
using Microsoft.Extensions.Logging;

namespace HyperPresentation.Platform.Linux.Accessibility.AtSpi;

/// <summary>What every request needs to know about the server it came to: the tree it serves and the bus name it is known by.</summary>
/// <param name="Tree">The elements being served.</param>
/// <param name="BusName">The unique name of the server's connection on the accessibility bus, which references to elements carry.</param>
/// <param name="Logger">The logger problems are reported to.</param>
[DebuggerDisplay("AtSpiSession: {BusName}")]
internal sealed record AtSpiSession(IAccessibleTree Tree, string BusName, ILogger Logger)
{
    /// <summary>Gets the number of the application element.</summary>
    internal int RootId => Tree.RootId;
}
