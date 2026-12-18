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
public sealed record AtSpiSession(IAccessibleTree Tree, string BusName, ILogger Logger)
{
    /// <summary>The desktop the registry named, once it has accepted the application.</summary>
    private AtSpiReference? _desktop;

    /// <summary>Gets the number of the application element.</summary>
    public int RootId => Tree.RootId;

    /// <summary>
    /// Gets the registry's desktop object, which the registry names when it accepts the application. It is the
    /// application's parent: a screen reader treats an application without it as unknown and speaks none of its events.
    /// </summary>
    public AtSpiReference? Desktop => _desktop;

    /// <summary>Takes the desktop the registry named.</summary>
    /// <param name="desktop">The desktop, or <see langword="null"/> when the registry named none.</param>
    public void SitOn(AtSpiReference? desktop) => _desktop = desktop;
}
