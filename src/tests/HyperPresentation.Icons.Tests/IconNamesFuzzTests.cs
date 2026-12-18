// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;

namespace HyperPresentation.Icons.Tests;

/// <summary>Checks that the names of icons declared inside a control are told apart from the names written in a layout, for any screen and place.</summary>
public sealed class IconNamesFuzzTests
{
    /// <summary>Fuzzes inline names: any screen and place gives an inline name that holds both, and two different ones give different names.</summary>
    [Test]
    [Category("Fuzz")]
    public void Inline_AnyScreenAndPlace_IsInlineAndHoldsBoth() =>
        Gen.Select(Gen.String, Gen.Int, Gen.String, Gen.Int).Sample(
            static (screen, start, otherScreen, otherStart) =>
            {
                var name = IconNames.Inline(screen, start);
                var other = IconNames.Inline(otherScreen, otherStart);
                var same = screen == otherScreen && start == otherStart;
                if (!IconNames.IsInline(name) || !name.Contains(screen, StringComparison.Ordinal) || !name.EndsWith($":{start}", StringComparison.Ordinal) || same != (name == other))
                {
                    throw new InvalidOperationException($"\"{name}\" is not the inline name of {screen} at {start}.");
                }
            },
            iter: FuzzCounts.Iterations);

    /// <summary>Fuzzes written names: a name is inline exactly when it starts with the one character no written name can start with.</summary>
    [Test]
    [Category("Fuzz")]
    public void IsInline_AnyName_IsTrueExactlyWhenItStartsWithTheMarker() =>
        Gen.Select(Gen.String, Gen.Bool).Sample(
            static (text, marked) =>
            {
                var name = marked ? $"\u0001{text}" : text;
                var expected = name.Length > 0 && name[0] == '\u0001';
                if (IconNames.IsInline(name) != expected)
                {
                    throw new InvalidOperationException($"\"{name}\" is not told apart by its marker.");
                }
            },
            iter: FuzzCounts.Iterations);
}
