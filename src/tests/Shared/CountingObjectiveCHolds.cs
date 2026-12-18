// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Rendering.Metal.ObjectiveC;

namespace HyperPresentation.Testing;

/// <summary>
/// Stands in for the Objective-C runtime's <c>objc_retain</c> and <c>objc_release</c>: it counts the holds taken and given back on
/// each address, so a test sees whether every hold a reference took or adopted was given back exactly once.
/// </summary>
internal sealed class CountingObjectiveCHolds : IObjectiveCHolds
{
    /// <summary>The holds taken minus the holds given back, by address.</summary>
    private readonly Dictionary<nint, int> _balance = [];

    /// <summary>Gets how many holds were taken.</summary>
    internal int Retains { get; private set; }

    /// <summary>Gets how many holds were given back.</summary>
    internal int Releases { get; private set; }

    /// <inheritdoc/>
    public void Retain(nint handle)
    {
        Retains++;
        _balance[handle] = BalanceOf(handle) + 1;
    }

    /// <inheritdoc/>
    public void Release(nint handle)
    {
        Releases++;
        _balance[handle] = BalanceOf(handle) - 1;
    }

    /// <summary>Gets the holds taken on an address minus those given back; an adopted hold given back counts as minus one.</summary>
    /// <param name="handle">The address.</param>
    /// <returns>The balance.</returns>
    internal int BalanceOf(nint handle) => _balance.TryGetValue(handle, out var balance) ? balance : 0;
}
