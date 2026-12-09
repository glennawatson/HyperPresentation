// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Conventions;
using HyperPresentation.Core.Input;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Generators shared by the fuzz tests.</summary>
internal static class FuzzInputs
{
    /// <summary>The number of cases each cheap property runs.</summary>
    internal const int Iterations = 2_000;

    /// <summary>The number of cases each property that decodes, renders or touches files runs.</summary>
    internal const int CostlyIterations = 200;

    /// <summary>The weight of the common, realistic choice in a weighted generator.</summary>
    internal const int Common = 8;

    /// <summary>The weight of the rare, hostile choice in a weighted generator.</summary>
    internal const int Rare = 1;

    /// <summary>The largest key value tried, well past the last defined key.</summary>
    private const int KeyLimit = 500;

    /// <summary>The largest value that sets only defined modifier bits.</summary>
    private const int ModifierBits = 15;

    /// <summary>Text fragments known to trip up parsers and label builders.</summary>
    private static readonly string[] Hostile = [string.Empty, " ", "KDE", "kde", "GNOME", "plasma:KDE", "\0", "\u202e", "..", "%00", "C:\\", "😀", new('x', KeyLimit)];

    /// <summary>Gets any defined key, the reserved Other, or a value outside the enumeration.</summary>
    internal static Gen<Key> Key { get; } = Gen.Frequency((Common, Gen.Enum<Key>()), (Rare, Gen.Int[-1, KeyLimit].Select(static value => (Key)value)));

    /// <summary>Gets any combination of modifiers, including bits no modifier uses.</summary>
    internal static Gen<KeyModifiers> Modifiers { get; } = Gen.Frequency(
        (Common, Gen.Int[0, ModifierBits].Select(static value => (KeyModifiers)value)),
        (Rare, Gen.Int.Select(static value => (KeyModifiers)value)));

    /// <summary>Gets the platform conventions, both the presets and arbitrary combinations.</summary>
    internal static Gen<InputConventions> Conventions { get; } = Gen.Frequency(
        (Common, Gen.OneOf(InputConventions.MacOS, InputConventions.Windows, InputConventions.Kde, InputConventions.Gnome)),
        (Rare, Gen.Select(Modifiers, Gen.Bool, Gen.Enum<DialogButtonOrder>(), Gen.Bool, static (word, arrows, order, symbols) => new InputConventions(word, arrows, order, symbols))));

    /// <summary>Gets text mixing hostile fragments with random strings, or null.</summary>
    internal static Gen<string?> Text { get; } = Gen.Frequency(
        (Common, Gen.OneOf(Hostile).Select(static text => (string?)text)),
        (Common, Gen.String.Select(static text => (string?)text)),
        (Rare, Gen.Const((string?)null)));
}
