// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Sheets;
using HyperPresentation.Controls.Tests.Fuzzing;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests;

/// <summary>
/// Every kind of element the library offers that a test can make without arguments, as the test generator writes it: how to make
/// each, the calls the fuzz tests make on it, the null checks of its properties and the members a layout can set. The parameter types
/// listed as not generated are services and backends the app supplies, which other tests cover with doubles, and elements, which the
/// fuzz cases add as children instead.
/// </summary>
[ElementCatalogue(typeof(IElement), typeof(GeneratedElementAttribute))]
[FuzzValuesFrom(typeof(PropertyValues))]
[FuzzValuesFrom(typeof(FuzzInputs))]
[FuzzNotGenerated(typeof(ICanvasContent))]
[FuzzNotGenerated(typeof(ITextClipboard))]
[FuzzNotGenerated(typeof(ISheetSource))]
[FuzzNotGenerated(typeof(IFrameSource))]
[FuzzNotGenerated(typeof(ISheetOverlay))]
[FuzzNotGenerated(typeof(SheetRenderer))]
[FuzzNotGenerated(typeof(RenderClient))]
[FuzzNotGenerated(typeof(TimeProvider))]
[FuzzNotGenerated(typeof(CancellationToken))]
[FuzzNotGenerated(typeof(IReadOnlyList<Tile>))]
[FuzzNotGenerated(typeof(IElement))]
[FuzzNotGenerated(typeof(TabPage))]
internal static partial class ElementKindCatalogue
{
    /// <summary>Gets every kind ordered by its name, as the layout schema and reference list them.</summary>
    /// <returns>The kinds.</returns>
    internal static ElementKind[] ByName()
    {
        var kinds = All.ToArray();
        Array.Sort(kinds, static (left, right) => string.CompareOrdinal(left.Name, right.Name));
        return kinds;
    }
}
