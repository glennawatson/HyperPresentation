// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Generator.Tests;

/// <summary>A view model with a member of each shape a layout can bind to, found or hidden in each way, and element types that cannot be made.</summary>
internal static class WideModel
{
    /// <summary>The C# source.</summary>
    internal const string Source = """
        namespace Sample;

        public class BaseModel { public string FromBase { get; set; } = ""; }

        public interface IFace { string FromFace { get; } }

        public enum Paper : byte { A4, Letter, Legal }

        public sealed class Wide : BaseModel, IFace
        {
            public Paper Sheet { get; set; }
            public ReactiveUI.Primitives.Signals.Signal<Paper> Sheets { get; } = new();
            string IFace.FromFace => "";
            public string this[int index] => "";
            public static string Shared { get; set; } = "";
            private string Hidden { get; set; } = "";
            public string Field = "";
            public bool Off;
            public bool On { get; set; }
            public int Count { get; set; }
            public decimal Price { get; set; }
            public double Size { get; set; }
            public double Fixed { get; init; }
            public double Locked { get; }
            public double Sealed { get; private set; }
            public const double Pi = 3;
            public readonly double Frozen;
            public ReactiveUI.Primitives.Signals.Signal<string> Typed { get; } = new();
            public System.IObservable<string> OnlyObservable { get; } = null!;
            public System.IObservable<double> OnlyDoubles { get; } = null!;
            public ReactiveUI.Primitives.Signals.Signal<int> Ints { get; } = new();
            public ReactiveUI.Primitives.Signals.Signal<bool> Flag { get; } = new();
            public ReactiveUI.Primitives.Signals.Signal<double> Doubles { get; } = new();
            public System.IObserver<bool> Sink { get; } = null!;
            public void Save() { }
            public void Pick(int value) { }
            public void Set(double value) { }
            public void Send(string text) { }
            public void ByRef(ref double value) { }
            public void ByOut(out double value) => value = 0;
            public void Generic<T>(T value) { }
            public void Anything<T>() { }
        }

        [HyperPresentation.Controls.Elements.GeneratedElement(HyperPresentation.Controls.Elements.ElementShape.Children)]
        public sealed partial class NeedsOrientation
        {
            public NeedsOrientation(int unused) { }
        }

        [HyperPresentation.Controls.Elements.GeneratedElement(HyperPresentation.Controls.Elements.ElementShape.Children)]
        public sealed partial class Sticky
        {
            public static string Shared { get; set; } = "";
            internal string Hidden { get; set; } = "";
            public string this[int index] { get => ""; set { } }
            [System.Obsolete] public string Tagged { get; set; } = "";
            [HyperPresentation.Controls.Declarative.UserChanges("Missing")] public string Gone { get; set; } = "";
            [HyperPresentation.Controls.Declarative.UserChanges("Plain")] public string Odd { get; set; } = "";
            public string Plain { get; set; } = "";
            [HyperPresentation.Controls.Declarative.UserChanges("Edited")] public string Note { get; set; } = "";
            public System.IObservable<string> Edited { get; } = null!;
        }

        [HyperPresentation.Controls.Elements.GeneratedElement(HyperPresentation.Controls.Elements.ElementShape.Children)]
        public sealed partial class PrivateConstructor
        {
            private PrivateConstructor() { }
        }
        """;

    /// <summary>Wraps a root element in a layout of the class Sample.View bound to <see cref="Source"/>'s Sample.Wide.</summary>
    /// <param name="root">The root element's JSON.</param>
    /// <returns>The layout.</returns>
    internal static string Layout(string root) => $$"""{ "class": "Sample.View", "viewModel": "Sample.Wide", "root": {{root}} }""";

    /// <summary>Runs the generator over a root element bound to the wide model.</summary>
    /// <param name="root">The root element's JSON.</param>
    /// <returns>The outcome.</returns>
    internal static Task<GeneratorOutcome> Run(string root) => GeneratorRun.Run(Layout(root), Source);
}
