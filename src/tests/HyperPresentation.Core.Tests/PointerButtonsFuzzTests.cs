// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Core.Input;
using HyperPresentation.Testing;

namespace HyperPresentation.Core.Tests;

/// <summary>Checks that the pointer buttons are distinct flags that combine without losing any.</summary>
public sealed class PointerButtonsFuzzTests
{
    /// <summary>Fuzzes the buttons: every button has its own name and number, and a name or a number is read back as the button it came from.</summary>
    [Test]
    [Category("Fuzz")]
    public void AnyButton_IsReadBackFromItsNameAndNumber() => EnumFuzz.RoundTrips<PointerButtons>();

    /// <summary>Fuzzes combinations: any buttons put together keep every button, and are read back from their names.</summary>
    [Test]
    [Category("Fuzz")]
    public void AnyButtons_CombineWithoutLosingOne() => EnumFuzz.Combines<PointerButtons>();
}
