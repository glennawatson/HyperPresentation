// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using Microsoft.CodeAnalysis;

namespace HyperPresentation.Controls.Generator.Tests;

/// <summary>Checks what the build works out of a view model's members: what a command takes, and which members never change.</summary>
public sealed class MemberFactsTests
{
    /// <summary>The commands and members asked about.</summary>
    private const string Source = """
        namespace ReactiveUI
        {
            public interface IReactiveCommand<in TParam, out TResult> { }
        }

        namespace Sample
        {
            public sealed class Run : ReactiveUI.IReactiveCommand<int, string> { }

            public sealed class Model
            {
                public ReactiveUI.IReactiveCommand<double, int> Face = null!;
                public Run Class = null!;
                public string Text = "";
                public readonly string FixedText = "";
                public int Number { get; init; }
                public int Counted { get; set; }
                public object Thing { get; } = new();
            }
        }
        """;

    /// <summary>The compiled members.</summary>
    private static readonly INamedTypeSymbol Model = GeneratorRun.Compile(Source).GetTypeByMetadataName("Sample.Model")!;

    /// <summary>Verifies a ReactiveUI command's type is found on the interface itself, on a class with it, and nowhere else.</summary>
    /// <param name="member">The member that holds the command.</param>
    /// <param name="taken">The type it takes, or empty for none.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("Face", "double")]
    [Arguments("Class", "int")]
    [Arguments("Text", "")]
    public async Task OfReactive_FindsWhatACommandTakes(string member, string taken) =>
        await Assert.That(CommandParameters.OfReactive(((IFieldSymbol)Model.GetMembers(member)[0]).Type)?.ToDisplayString() ?? string.Empty).IsEqualTo(taken);

    /// <summary>Verifies a type that is not known takes nothing known.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task OfReactive_WithoutAType_IsNull() => await Assert.That(CommandParameters.OfReactive(null)).IsNull();

    /// <summary>Verifies only a text or a value that cannot be set again is fixed, as what another object holds can still change.</summary>
    /// <param name="member">The member.</param>
    /// <param name="isFixed">Whether it is.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("FixedText", true)]
    [Arguments("Number", true)]
    [Arguments("Text", false)]
    [Arguments("Counted", false)]
    [Arguments("Thing", false)]
    public async Task IsFixed_IsForValuesSetOnce(string member, bool isFixed) =>
        await Assert.That(ViewModelMembers.IsFixed(Model.GetMembers(member)[0])).IsEqualTo(isFixed);
}
