// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Icons;

namespace HyperPresentation.Icons.Tests;

/// <summary>Checks that the names of the end points and the frameworks they bake for agree with each other for any name and any framework.</summary>
public sealed class EndPointsFuzzTests
{
    /// <summary>The end points' names.</summary>
    private static readonly string[] Names = [EndPoints.Linux, EndPoints.Windows, EndPoints.Apple];

    /// <summary>Fuzzes the names of frameworks: any framework, defined or not, gives the name of an end point or nothing, and nothing exactly for none.</summary>
    [Test]
    [Category("Fuzz")]
    public void NameOf_AnyFramework_IsAnEndPointOrNothingForNone() =>
        Gen.Int.Sample(
            static number =>
            {
                var target = (BakeTarget)number;
                var name = EndPoints.NameOf(target);
                var known = Array.IndexOf(Names, name) >= 0;
                if (known == (name.Length == 0) || (EndPoints.TargetOf(name) == BakeTarget.None) != (name.Length == 0))
                {
                    throw new InvalidOperationException($"{target} gave \"{name}\".");
                }
            },
            iter: FuzzCounts.Iterations);

    /// <summary>Fuzzes the round trip: an end point's name in any letter case gives a framework whose end point is the same one.</summary>
    [Test]
    [Category("Fuzz")]
    public void TargetOf_AnyCaseOfAnEndPoint_IsNamedBackByNameOf() =>
        Gen.Select(Gen.Int[0, Names.Length - 1], Gen.Bool.Array[0, Names[0].Length + Names[1].Length]).Sample(
            static (index, flips) =>
            {
                var letters = new System.Text.StringBuilder();
                for (var i = 0; i < Names[index].Length; i++)
                {
                    var upper = i < flips.Length && flips[i];
                    _ = letters.Append(upper ? char.ToUpperInvariant(Names[index][i]) : char.ToLowerInvariant(Names[index][i]));
                }

                var spelled = letters.ToString();
                var target = EndPoints.TargetOf(spelled);
                if (target == BakeTarget.None || EndPoints.NameOf(target) != Names[index])
                {
                    throw new InvalidOperationException($"{spelled} was not read back as {Names[index]}.");
                }
            },
            iter: FuzzCounts.Iterations);

    /// <summary>Fuzzes the names of the end points: they are distinct, not empty, and each is read as a different framework.</summary>
    [Test]
    [Category("Fuzz")]
    public void Names_AnyTwoEndPoints_AreDistinctAndBakeForDifferentFrameworks() =>
        Gen.Select(Gen.Int[0, Names.Length - 1], Gen.Int[0, Names.Length - 1]).Sample(
            static (first, second) =>
            {
                var same = first == second;
                if (Names[first].Length == 0 || same != (Names[first] == Names[second]) || same != (EndPoints.TargetOf(Names[first]) == EndPoints.TargetOf(Names[second])))
                {
                    throw new InvalidOperationException("Two end points share a name or a framework.");
                }
            },
            iter: FuzzCounts.Iterations);
}
