// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Platform.Linux.Accessibility.AtSpi;

namespace HyperPresentation.Windowing.Tests.Accessibility;

/// <summary>Checks how the method and property tables are found for interfaces the server does and does not have.</summary>
public sealed class AtSpiInterfacesTests
{
    /// <summary>The name of an interface the server does not have.</summary>
    private const string Missing = "org.example.Nothing";

    /// <summary>Verifies that an unknown interface has no methods, properties or description.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task UnknownInterface_HasNothing()
    {
        await Assert.That(AtSpiInterfaces.TryGetMethod(Missing, "Anything", out _)).IsFalse();
        await Assert.That(AtSpiInterfaces.TryGetProperty(Missing, "Anything", out _)).IsFalse();
        await Assert.That(AtSpiInterfaces.GetMethodNames(Missing)).IsEmpty();
        await Assert.That(AtSpiInterfaces.GetPropertyNames(Missing)).IsEmpty();
        await Assert.That(AtSpiInterfaces.GetProperties(Missing)).IsEmpty();
        await Assert.That(AtSpiIntrospection.MembersOf(Missing)).IsEmpty();
    }

    /// <summary>Verifies that a known interface that has no properties gives none.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task InterfaceWithoutProperties_GivesNone()
    {
        await Assert.That(AtSpiInterfaces.GetPropertyNames(AtSpiNames.ComponentInterface)).IsEmpty();
        await Assert.That(AtSpiInterfaces.GetMethodNames(AtSpiNames.ComponentInterface)).Contains("GetExtents");
    }
}
