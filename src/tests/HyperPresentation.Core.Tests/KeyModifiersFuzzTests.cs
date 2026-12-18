// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Core.Input;
using HyperPresentation.Testing;

namespace HyperPresentation.Core.Tests;

/// <summary>Checks that the modifier keys are distinct flags that combine without losing any.</summary>
public sealed class KeyModifiersFuzzTests
{
    /// <summary>Fuzzes the modifiers: every modifier has its own name and number, and a name or a number is read back as the modifier it came from.</summary>
    [Test]
    [Category("Fuzz")]
    public void AnyModifier_IsReadBackFromItsNameAndNumber() => EnumFuzz.RoundTrips<KeyModifiers>();

    /// <summary>Fuzzes combinations: any modifiers put together keep every modifier, and are read back from their names.</summary>
    [Test]
    [Category("Fuzz")]
    public void AnyModifiers_CombineWithoutLosingOne() => EnumFuzz.Combines<KeyModifiers>();
}
