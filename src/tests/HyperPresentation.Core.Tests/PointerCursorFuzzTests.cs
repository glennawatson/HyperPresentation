// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Core.Input;
using HyperPresentation.Testing;

namespace HyperPresentation.Core.Tests;

/// <summary>Checks that the pointer cursors have distinct names and numbers, and are read back from both.</summary>
public sealed class PointerCursorFuzzTests
{
    /// <summary>Fuzzes the cursors: every cursor has its own name and number, and a name or a number is read back as the cursor it came from.</summary>
    [Test]
    [Category("Fuzz")]
    public void AnyCursor_IsReadBackFromItsNameAndNumber() => EnumFuzz.RoundTrips<PointerCursor>();
}
