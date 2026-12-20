// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Generator.Pooling;

namespace HyperPresentation.Controls.Generator.Tests;

/// <summary>Checks the values passed between the generator's steps compare by value, and the lookups behave in projects missing types.</summary>
public sealed class PipelineValueTests
{
    /// <summary>The path of the first layout.</summary>
    private const string First = "/a.ui.json";

    /// <summary>The class the second layout builds.</summary>
    private const string SecondClass = "Sample.B";

    /// <summary>Verifies that plain arrays compare item by item and hash their items.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ArrayComparer_ComparesByItems()
    {
        string[] names = ["a", "c"];
        string?[] withNull = ["a", null];
        var comparer = ArrayComparer<string>.Instance;

        await Assert.That(comparer.Equals(names, ["a", "c"])).IsTrue();
        await Assert.That(comparer.Equals(names, names)).IsTrue();
        await Assert.That(comparer.GetHashCode(names)).IsEqualTo(comparer.GetHashCode(["a", "c"]));
        await Assert.That(comparer.Equals(names, ["a", "b"])).IsFalse();
        await Assert.That(comparer.Equals(names, ["a"])).IsFalse();
        await Assert.That(comparer.Equals(names, null)).IsFalse();
        await Assert.That(ArrayEquality.Hash<string>(null)).IsEqualTo(0);
        await Assert.That(ArrayEquality.Equal(withNull, ["a", null])).IsTrue();
        await Assert.That(ArrayEquality.Hash(withNull)).IsEqualTo(ArrayEquality.Hash(withNull.ToArray()));
    }

    /// <summary>Verifies that a layout repeats a class only when an earlier layout builds it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Repeats_OnlyAfterAnEarlierLayout()
    {
        LayoutView[] catalog = [new(First, "Sample.A", "Sample.M"), new("/b.ui.json", SecondClass, "Sample.M")];

        await Assert.That(LayoutCatalog.Repeats(catalog, "/c.ui.json", SecondClass)).IsTrue();
        await Assert.That(LayoutCatalog.Repeats(catalog, "/c.ui.json", "Sample.C")).IsFalse();
        await Assert.That(LayoutCatalog.Repeats(catalog, First, SecondClass)).IsFalse();
        await Assert.That(LayoutCatalog.Repeats([], First, "Sample.A")).IsFalse();
    }

    /// <summary>Verifies that a layout is listed only when its class could be told.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Lists_OnlyALayoutInTheCatalog()
    {
        LayoutView[] catalog = [new("/earlier.ui.json", "Sample.Earlier", string.Empty), new(First, SecondClass, string.Empty)];

        await Assert.That(LayoutCatalog.Lists(catalog, First)).IsTrue();
        await Assert.That(LayoutCatalog.Lists(catalog, "/missing.ui.json")).IsFalse();
        await Assert.That(LayoutCatalog.Lists([], First)).IsFalse();
    }

    /// <summary>Verifies that a project with the element interfaces but no change reports or commands follows and runs nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task KnownSymbols_WithoutObjectModel()
    {
        var compilation = GeneratorRun.CompileWithoutLibraries(
            "namespace HyperPresentation.Controls.Elements { public interface IElement { } public interface IPanel { } } public sealed class Model { }");
        var symbols = KnownSymbols.From(compilation)!;
        var model = compilation.GetTypeByMetadataName("Model")!;

        await Assert.That(symbols.Notifies(model)).IsFalse();
        await Assert.That(symbols.IsCommand(model)).IsFalse();
    }
}
