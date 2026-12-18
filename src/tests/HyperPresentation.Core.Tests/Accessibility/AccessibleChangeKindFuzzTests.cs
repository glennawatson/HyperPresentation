// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Core.Accessibility;
using HyperPresentation.Testing;

namespace HyperPresentation.Core.Tests.Accessibility;

/// <summary>Checks that the kinds of accessibility change have distinct names and numbers, and are read back from both.</summary>
public sealed class AccessibleChangeKindFuzzTests
{
    /// <summary>Fuzzes the kinds: every kind has its own name and number, and a name or a number is read back as the kind it came from.</summary>
    [Test]
    [Category("Fuzz")]
    public void AnyKind_IsReadBackFromItsNameAndNumber() => EnumFuzz.RoundTrips<AccessibleChangeKind>();
}
