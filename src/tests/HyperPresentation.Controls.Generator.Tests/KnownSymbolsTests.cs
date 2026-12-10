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

    /// <summary>A source with one empty class, for a compilation that needs no types of its own.</summary>
    private const string PlainClass = "class C { }";

    /// <summary>Verifies that a project that does not reference the controls has no known symbols.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task From_WithoutTheControlsIsNull() =>
        await Assert.That(KnownSymbols.From(GeneratorRun.CompileWithoutHyperPresentation(PlainClass))).IsNull();

    /// <summary>Verifies that with the controls referenced, the element and panel and the observable types are found.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task From_WithTheControlsFindsTheTypes()
    {
        var symbols = KnownSymbols.From(GeneratorRun.Compile(PlainClass))!;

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

    /// <summary>Verifies that a type has no marked shape in a project without the marker attribute, and the shape its attribute names otherwise.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task MarkedShape_ReadsTheAttributeWhenTheProjectHasIt()
    {
        var compilation = GeneratorRun.Compile("""
            using HyperPresentation.Controls.Elements;

            [GeneratedElement(ElementShape.Rows)]
            partial class Marked { }

            [GeneratedElement]
            partial class Bare { }

            [GeneratedElement(Missing.Shape, Missing.Way)]
            partial class Broken { }

            [System.Obsolete]
            class Plain { }
            """);
        var marker = compilation.GetTypeByMetadataName(ElementGenerator.AttributeName);
        var marked = compilation.GetTypeByMetadataName("Marked")!;
        var bare = compilation.GetTypeByMetadataName("Bare")!;
        var plain = compilation.GetTypeByMetadataName("Plain")!;

        await Assert.That(KnownSymbols.MarkedShape(marked, null)).IsEqualTo(-1);
        await Assert.That(KnownSymbols.MarkedShape(marked, marker)).IsEqualTo((int)Elements.ElementShape.Rows);
        await Assert.That(KnownSymbols.MarkedShape(bare, marker)).IsEqualTo(-1);
        await Assert.That(KnownSymbols.MarkedShape(compilation.GetTypeByMetadataName("Broken")!, marker)).IsEqualTo(-1);
        await Assert.That(KnownSymbols.MarkedShape(plain, marker)).IsEqualTo(-1);
    }

    /// <summary>Verifies that a type that is not a named type, such as an array, is neither observed nor observing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObservedBy_AnArrayIsNull()
    {
        var compilation = GeneratorRun.Compile(PlainClass);
        var symbols = KnownSymbols.From(compilation)!;
        var array = compilation.CreateArrayTypeSymbol(compilation.GetSpecialType(Microsoft.CodeAnalysis.SpecialType.System_Int32));

        await Assert.That(symbols.ObservedBy(array)).IsNull();
        await Assert.That(symbols.ObserverOf(array)).IsNull();
    }
}
