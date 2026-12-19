// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;

namespace HyperPresentation.Controls.Generator.Tests;

/// <summary>Checks that the frozen layout values the generator caches compare and hash by what they hold, so a changed layout is rewritten.</summary>
public sealed class SpecEqualityFuzzTests
{
    /// <summary>The longest list of initializers or bindings made.</summary>
    private const int MaxItems = 3;

    /// <summary>The largest place a parent or owner has.</summary>
    private const int MaxPlace = 3;

    /// <summary>Gets a short text, from few letters so two are often alike.</summary>
    private static Gen<string> Text { get; } = Gen.String[Gen.Char["ab"], 0, 2];

    /// <summary>Gets a list of short texts.</summary>
    private static Gen<string[]> Texts { get; } = Text.Array[0, MaxItems];

    /// <summary>Gets the property that holds an element.</summary>
    private static Gen<ElementSlot> Slots { get; } =
        Gen.Select(Gen.Int[-1, MaxPlace], Text, Gen.Bool, static (owner, member, adds) => new ElementSlot(owner, member, adds));

    /// <summary>Gets an element spec.</summary>
    private static Gen<ElementSpec> Elements { get; } = Gen.Select(
        Gen.Select(Text, Gen.Int[-1, MaxPlace], Slots, Text),
        Gen.Select(Text, Text, Gen.Bool, Texts, Texts),
        static (first, second) => new ElementSpec(first.Item1, first.Item2, first.Item3, first.Item4, second.Item1, second.Item2, second.Item3, second.Item4, second.Item5));

    /// <summary>Gets a view spec.</summary>
    private static Gen<ViewSpec> Views { get; } = Gen.Select(
        Gen.Select(Text, Text, Text, Text),
        Gen.Select(Text, Text, Elements.Array[0, MaxItems], Texts, Texts, Texts),
        static (first, second) => new ViewSpec(first.Item1, first.Item2, first.Item3, first.Item4, second.Item1, second.Item2, second.Item3, second.Item4, second.Item5, second.Item6));

    /// <summary>Verifies element specs are equal exactly when every part is, and equal ones hash alike.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task ElementSpec_EqualsByEveryPart()
    {
        Elements.Equality(static fields => fields
            .Compared(static (spec, value) => spec with { TypeName = value }, Text)
            .Compared(static (spec, value) => spec with { Parent = value }, Gen.Int)
            .Compared(static (spec, value) => spec with { Slot = value }, Slots)
            .Compared(static (spec, value) => spec with { Variable = value }, Text)
            .Compared(static (spec, value) => spec with { Field = value }, Text)
            .Compared(static (spec, value) => spec with { Property = value }, Text)
            .Compared(static (spec, value) => spec with { Kept = value }, Gen.Bool)
            .Compared(static (spec, value) => spec with { Initializers = [value] }, Text)
            .Compared(static (spec, value) => spec with { Assignments = [value] }, Text));

        await Assert.That(new ElementSpec("a", 0, ElementSlot.None, "b", "c", "d", true, [], []).Equals((ElementSpec?)null)).IsFalse();
    }

    /// <summary>Verifies view specs are equal exactly when every part is, and equal ones hash alike.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task ViewSpec_EqualsByEveryPart()
    {
        Views.Equality(static fields => fields
            .Compared(static (spec, value) => spec with { Layout = value }, Text)
            .Compared(static (spec, value) => spec with { Namespace = value }, Text)
            .Compared(static (spec, value) => spec with { ClassName = value }, Text)
            .Compared(static (spec, value) => spec with { ViewModel = value }, Text)
            .Compared(static (spec, value) => spec with { BuiltHook = value }, Text)
            .Compared(static (spec, value) => spec with { BoundHook = value }, Text)
            .Compared(static (spec, value) => spec with { Elements = [value] }, Elements)
            .Compared(static (spec, value) => spec with { Icons = [value] }, Text)
            .Compared(static (spec, value) => spec with { Bindings = [value] }, Text)
            .Compared(static (spec, value) => spec with { Setup = [value] }, Text));

        await Assert.That(new ViewSpec("a", "b", "c", "d", "e", "f", [], [], [], []).Equals((ViewSpec?)null)).IsFalse();
    }
}
