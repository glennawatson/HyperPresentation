// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Core.Accessibility;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Windowing.Tests;

/// <summary>The values the windowing library's members take that the test generator cannot build itself.</summary>
internal static class WindowingValues
{
    /// <summary>Gets accessibility trees to walk, or null.</summary>
    internal static Gen<IAccessibleTree?> Trees { get; } = FuzzValues.OrNull(Gen.Const<IAccessibleTree>(static () => new FakeAccessibleTree()));

    /// <summary>Gets a menu item's action, which does nothing, or null.</summary>
    internal static Gen<Action?> Actions { get; } = FuzzValues.OrNull(Gen.Const((Action)Nothing));

    /// <summary>Gets lists of menu separators, or null.</summary>
    internal static Gen<NativeMenuItem[]?> MenuItems { get; } =
        FuzzValues.OrNull(Gen.Int[0, FuzzValues.ListLength].Select(static count => Enumerable.Repeat(NativeMenuItem.Separator, count).ToArray()));

    /// <summary>Does nothing, as the action of a generated menu item.</summary>
    private static void Nothing()
    {
        // A menu item's action only runs when a native menu is chosen, which no fuzzed call does.
    }
}
