// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Generator.Tests;

/// <summary>
/// Checks the element members the element generator writes for each shape of control: a plain element, a panel and a row view, sealed
/// or not, in a namespace or not, with or without its own release and the field setters it calls.
/// </summary>
public sealed class ElementGeneratorTests
{
    /// <summary>A sealed horizontal panel that releases its own resources and calls both field setters.</summary>
    private const string Panel = """
        namespace Sample;

        using HyperPresentation.Controls.Elements;
        using HyperPresentation.Core.Layout;

        public sealed partial class Strip : IGenerated, IHorizontal
        {
            private int _gap;
            private int _tone;

            public int Gap { get => _gap; set => _ = SetLayout(ref _gap, value); }

            public int Tone { get => _tone; set => _ = SetPaint(ref _tone, value); }

            private void Release() => Helper.Note();
        }

        internal static class Helper
        {
            public static void Note() { }
        }
        """;

    /// <summary>A row view that is not sealed and has no release of its own, calling a method by its plain name.</summary>
    private const string Rows = """
        namespace Sample;

        using HyperPresentation.Controls.Elements;

        public partial class Rows : IGenerated, IRowView
        {
            public int RowCount => Twice(1);

            public int CurrentRow { get; private set; } = -1;

            public void ChooseRow(int row) => CurrentRow = row;

            public void ActivateRow() { }

            private static int Twice(int value) => value * 2;
        }
        """;

    /// <summary>A sealed plain element in the global namespace that releases its own resources.</summary>
    private const string Global = """
        using HyperPresentation.Controls.Elements;

        public sealed partial class Plain : IGenerated
        {
            private void Release() { }
        }
        """;

    /// <summary>Verifies that a panel, a row view and a plain element in the global namespace each get members that compile.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task EveryShape_Compiles()
    {
        var outcome = await GeneratorRun.RunFiles([], Panel, Rows, Global);
        var elements = outcome.Elements;

        await Assert.That(outcome.Errors).IsEmpty();
        await Assert.That(elements).Contains("public partial class Strip : IPanel");
        await Assert.That(elements).Contains("new(Orientation.Horizontal)");
        await Assert.That(elements).Contains("Panels.DisposeChildren(this);");
        await Assert.That(elements).Contains("private bool SetPaint<T>");
        await Assert.That(elements).Contains("private bool SetLayout<T>");
        await Assert.That(elements).Contains("public partial class Rows : IRowView");
        await Assert.That(elements).Contains("private readonly RowViewState _rowViewState = new();");
        await Assert.That(elements).Contains("_elementState.ContextMenu?.Dispose();");
        await Assert.That(elements).Contains("public Menu? ContextMenu");
        await Assert.That(elements).Contains("GC.SuppressFinalize(this);");
        await Assert.That(elements).Contains("public partial class Plain : IElement");
        await Assert.That(elements).Contains("            Release();");
    }

    /// <summary>
    /// Verifies that each property that reports its changes gets an observable an app can use, and that one that only stores its value, one
    /// the element keeps from designers and one no app can set get none unless they are stored with a helper that reports.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task EachReportingProperty_HasAnObservable()
    {
        const string Gauge = """
            namespace Sample;

            using System;
            using System.ComponentModel;
            using HyperPresentation.Controls.Elements;

            public sealed partial class Gauge : IGenerated
            {
                public double Level { get; set => SetPaint(ref field, value); }

                public string? Unit { get; set => SetLayout(ref field, value); }

                public bool IsBusy { get; private set => SetValue(ref field, value); }

                [Browsable(false)]
                public double Scroll { get; set => SetValue(ref field, value); }

                [Browsable(false)]
                public int Inner { get; set => field = Math.Max(0, value); }

                public int Stored { get; set; }

                public int Kept { get; private set => field = value; }

                public int Fixed { get; init; }

                public static int Shared { get; set => field = value; }
            }

            internal static class App
            {
                public static void Follow(Gauge gauge, IObserver<double> level, IObserver<string?> unit, IObserver<bool> busy)
                {
                    gauge.WhenLevelChanged.Subscribe(level);
                    gauge.WhenUnitChanged.Subscribe(unit);
                    gauge.WhenIsBusyChanged.Subscribe(busy);
                    gauge.WhenScrollChanged.Subscribe(level);
                    gauge.WhenIsEnabledChanged.Subscribe(busy);
                }
            }
            """;

        var outcome = await GeneratorRun.RunFiles([], Gauge);

        await Assert.That(outcome.Errors).IsEmpty();
        foreach (var name in new[] { "Inner", "Stored", "Kept", "Fixed", "Shared" })
        {
            await Assert.That(outcome.Elements).DoesNotContain($"When{name}Changed");
        }
    }

    /// <summary>
    /// Verifies that only the part of a partial class that lists the shape interface asks for members, so another part that lists
    /// other bases adds none, and a class that lists no shape interface is left alone.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task OnlyThePartThatListsTheShape_AsksForMembers()
    {
        const string Shaped = """
            using HyperPresentation.Controls.Elements;

            public sealed partial class Odd : IGenerated { }

            public sealed partial class Odd : System.IDisposable { }

            public sealed partial class Bare : System.IDisposable { }
            """;

        var outcome = await GeneratorRun.RunFiles([], Shaped);

        await Assert.That(outcome.Elements).Contains("public partial class Odd : IElement");
        await Assert.That(outcome.Elements).DoesNotContain("class Bare");
    }
}
