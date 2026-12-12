// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections;

namespace HyperPresentation.Controls.Generator.Tests;

/// <summary>Checks the values passed between the generator's steps compare by value, and the lookups behave in projects missing types.</summary>
public sealed class PipelineValueTests
{
    /// <summary>The path of the first layout.</summary>
    private const string First = "/a.ui.json";

    /// <summary>The class the second layout builds.</summary>
    private const string SecondClass = "Sample.B";

    /// <summary>Verifies that arrays compare item by item, hash their items, and enumerate as plain sequences.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task EquatableArray_ComparesByItems()
    {
        var names = new EquatableArray<string>(["a", "c"]);
        var same = new EquatableArray<string>(["a", "c"]);
        var other = new EquatableArray<string>(["a", "b"]);
        var count = 0;
        foreach (var item in (IEnumerable)names)
        {
            count++;
        }

        await Assert.That(names.Equals(same)).IsTrue();
        await Assert.That(names.GetHashCode()).IsEqualTo(same.GetHashCode());
        await Assert.That(names.Equals(other)).IsFalse();
        await Assert.That(names.Equals("a")).IsFalse();
        await Assert.That(count).IsEqualTo(1 + 1);
    }

    /// <summary>Verifies that a layout repeats a class only when an earlier layout builds it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Repeats_OnlyAfterAnEarlierLayout()
    {
        var catalog = new EquatableArray<LayoutView>([new(First, "Sample.A", "Sample.M"), new("/b.ui.json", SecondClass, "Sample.M")]);

        await Assert.That(LayoutCatalog.Repeats(catalog, "/c.ui.json", SecondClass)).IsTrue();
        await Assert.That(LayoutCatalog.Repeats(catalog, "/c.ui.json", "Sample.C")).IsFalse();
        await Assert.That(LayoutCatalog.Repeats(catalog, First, SecondClass)).IsFalse();
        await Assert.That(LayoutCatalog.Repeats(EquatableArray<LayoutView>.Empty, First, "Sample.A")).IsFalse();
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
