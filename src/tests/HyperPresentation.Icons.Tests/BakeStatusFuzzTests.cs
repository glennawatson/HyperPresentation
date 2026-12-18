// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Icons.Tests;

/// <summary>Checks that the results of a bake have distinct names and numbers, which the manifest writes and reads back.</summary>
public sealed class BakeStatusFuzzTests
{
    /// <summary>Fuzzes the results: every result has its own name and number, and a name or a number is read back as the result it came from.</summary>
    [Test]
    [Category("Fuzz")]
    public void AnyStatus_IsReadBackFromItsNameAndNumber() => EnumFuzz.RoundTrips<BakeStatus>();
}
