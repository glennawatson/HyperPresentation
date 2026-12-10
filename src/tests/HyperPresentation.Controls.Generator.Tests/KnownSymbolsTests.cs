// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Generator.Tests;

/// <summary>Checks the symbols the generator looks for, in a project with and without the controls.</summary>
public sealed class KnownSymbolsTests
{
    /// <summary>The element types, written without a library that holds the observable types.</summary>
    private const string Stubs = """
        namespace HyperPresentation.Controls.Elements
        {
            public interface IElement { }
            public interface IPanel : IElement { }
        }
        """;

    /// <summary>Verifies that a project that does not reference the controls has no known symbols.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task From_WithoutTheControlsIsNull() =>
        await Assert.That(KnownSymbols.From(GeneratorRun.CompileWithoutHyperPresentation("class C { }"))).IsNull();

    /// <summary>Verifies that with the controls referenced, the element and panel and the observable types are found.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task From_WithTheControlsFindsTheTypes()
    {
        var symbols = KnownSymbols.From(GeneratorRun.Compile("class C { }"))!;

        await Assert.That(symbols.Element.Name).IsEqualTo("IElement");
        await Assert.That(symbols.Panel.Name).IsEqualTo("IPanel");
        await Assert.That(symbols.Observable).IsNotNull();
        await Assert.That(symbols.Observer).IsNotNull();
        await Assert.That(symbols.UserChanges).IsNotNull();
    }

    /// <summary>Verifies that where the observable types are missing, no type is observed or observing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObservedBy_WithoutTheObservableTypesIsNull()
    {
        var symbols = KnownSymbols.From(GeneratorRun.CompileWithoutLibraries(Stubs))!;

        await Assert.That(symbols.Observable).IsNull();
        await Assert.That(symbols.ObservedBy(symbols.Element)).IsNull();
        await Assert.That(symbols.ObserverOf(symbols.Panel)).IsNull();
    }

    /// <summary>Verifies that a type is observed by the argument of its observable interface, and not by a type with none.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObservedBy_FindsTheArgumentOfTheInterface()
    {
        var compilation = GeneratorRun.Compile("""
            class Counts : System.IObservable<int>, System.IObserver<int>
            {
                public System.IDisposable Subscribe(System.IObserver<int> observer) => null!;
                public void OnNext(int value) { }
                public void OnError(System.Exception error) { }
                public void OnCompleted() { }
            }

            class Plain { }
            """);
        var symbols = KnownSymbols.From(compilation)!;
        var counts = compilation.GetTypeByMetadataName("Counts")!;
        var plain = compilation.GetTypeByMetadataName("Plain")!;

        await Assert.That(symbols.ObservedBy(counts)!.SpecialType).IsEqualTo(Microsoft.CodeAnalysis.SpecialType.System_Int32);
        await Assert.That(symbols.ObserverOf(counts)!.SpecialType).IsEqualTo(Microsoft.CodeAnalysis.SpecialType.System_Int32);
        await Assert.That(symbols.ObservedBy(plain)).IsNull();
    }
}
