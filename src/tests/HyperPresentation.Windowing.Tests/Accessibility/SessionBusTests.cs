// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Platform.Linux.DBus;
using ReactiveUI.Primitives;

namespace HyperPresentation.Windowing.Tests.Accessibility;

/// <summary>Picks the session bus address and connects to it.</summary>
public sealed class SessionBusTests
{
    /// <summary>An address the variable gives.</summary>
    private const string VariableAddress = "unix:path=/run/variable";

    /// <summary>An address the library read when the process started.</summary>
    private const string StartAddress = "unix:path=/run/start";

    /// <summary>Verifies that the variable as it is now wins, and the address read at start is used only when the variable is empty.</summary>
    /// <param name="variable">The variable's value.</param>
    /// <param name="atStart">The address read at start.</param>
    /// <param name="expected">The address picked.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(VariableAddress, StartAddress, VariableAddress)]
    [Arguments(null, StartAddress, StartAddress)]
    [Arguments("", StartAddress, StartAddress)]
    [Arguments(null, null, null)]
    [Arguments("", "", null)]
    public async Task AddressOf_PrefersTheVariable(string? variable, string? atStart, string? expected) =>
        await Assert.That(SessionBus.AddressOf(variable, atStart)).IsEqualTo(expected);

    /// <summary>Verifies that no address gives no connection.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TryConnect_WithoutAnAddress_GivesNothing() =>
        await Assert.That(await SessionBus.TryConnect(null).ToTask()).IsNull();
}
