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

    /// <summary>Verifies that where the interfaces of rows are missing, no type shows any, and a type that has one does where they are there.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Rows_AreKnownByTheirInterfaces()
    {
        var bare = KnownSymbols.From(GeneratorRun.CompileWithoutLibraries(Stubs))!;
        var compilation = GeneratorRun.Compile(PlainClass);
        var symbols = KnownSymbols.From(compilation)!;
        var tree = compilation.GetTypeByMetadataName("HyperPresentation.Controls.Elements.TreeView")!;
        var table = compilation.GetTypeByMetadataName("HyperPresentation.Controls.Elements.Table")!;
        var tiles = compilation.GetTypeByMetadataName("HyperPresentation.Controls.Elements.TileView")!;

        using (Assert.Multiple())
        {
            await Assert.That(bare.ShowsTree(bare.Element) || bare.OpensNodes(bare.Element) || bare.ShowsCells(bare.Element) || bare.ShowsTiles(bare.Element)).IsFalse();
            await Assert.That(symbols.ShowsTree(tree)).IsTrue();
            await Assert.That(symbols.OpensNodes(tree)).IsTrue();
            await Assert.That(symbols.ShowsCells(table)).IsTrue();
            await Assert.That(symbols.ShowsCells(tiles)).IsFalse();
            await Assert.That(symbols.ShowsTiles(tiles)).IsTrue();
            await Assert.That(symbols.ShowsTiles(table)).IsFalse();
        }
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

    /// <summary>Verifies that a type's shape is read from the shape interface it lists, and a type that lists none has no shape.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Shape_IsReadFromTheInterfaceTheTypeLists()
    {
        var compilation = GeneratorRun.Compile("""
            using HyperPresentation.Controls.Elements;

            partial class Rows : IGenerated, IRowView { }

            partial class Across : IGenerated, IHorizontal { }

            partial class Down : IGenerated, IPanel { }

            partial class Lone : IGenerated { }

            class Plain : System.IDisposable { public void Dispose() { } }
            """);
        var symbols = KnownSymbols.From(compilation)!;
        var rows = compilation.GetTypeByMetadataName("Rows")!;
        var across = compilation.GetTypeByMetadataName("Across")!;
        var down = compilation.GetTypeByMetadataName("Down")!;
        var single = compilation.GetTypeByMetadataName("Lone")!;
        var plain = compilation.GetTypeByMetadataName("Plain")!;

        using (Assert.Multiple())
        {
            await Assert.That(GeneratedShapes.Of(rows)).IsEqualTo(GeneratedShapes.RowView);
            await Assert.That(GeneratedShapes.Of(across)).IsEqualTo(GeneratedShapes.Row);
            await Assert.That(GeneratedShapes.Of(down)).IsEqualTo(GeneratedShapes.Column);
            await Assert.That(GeneratedShapes.Of(single)).IsEqualTo(GeneratedShapes.Plain);
            await Assert.That(GeneratedShapes.Of(plain)).IsEqualTo(GeneratedShapes.None);
            await Assert.That(symbols.IsElement(single)).IsTrue();
            await Assert.That(symbols.IsPanel(across)).IsTrue();
            await Assert.That(symbols.IsPanel(down)).IsTrue();
            await Assert.That(symbols.IsPanel(rows)).IsFalse();
            await Assert.That(symbols.IsElement(plain)).IsFalse();
            await Assert.That(GeneratedShapes.OrientationOf(GeneratedShapes.Row)).IsEqualTo(1);
            await Assert.That(GeneratedShapes.OrientationOf(GeneratedShapes.Column)).IsEqualTo(0);
        }
    }

    /// <summary>Verifies that where the row interfaces are missing, no type shows rows, a tree or rows that open.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task RowShapes_WithoutTheRowInterfacesAreNotShown()
    {
        var symbols = KnownSymbols.From(GeneratorRun.CompileWithoutLibraries(Stubs))!;

        await Assert.That(symbols.TextRows).IsNull();
        await Assert.That(symbols.TreeRows).IsNull();
        await Assert.That(symbols.ActivatableRows).IsNull();
        await Assert.That(symbols.ShowsRows(symbols.Element)).IsFalse();
        await Assert.That(symbols.ShowsTree(symbols.Panel)).IsFalse();
        await Assert.That(symbols.OpensRows(symbols.Element)).IsFalse();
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
