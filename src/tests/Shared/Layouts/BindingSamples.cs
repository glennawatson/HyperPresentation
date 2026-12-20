// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Immutable;
using Microsoft.CodeAnalysis;

namespace HyperPresentation.Testing;

/// <summary>The view models and layouts the binding feature tests compile.</summary>
internal static class BindingSamples
{
    /// <summary>The path of the hub layout.</summary>
    internal const string HubPath = "/project/Views/Hub.ui.json";

    /// <summary>The view models: a hub that reports changes, with items, a command, interactions and plain members.</summary>
    internal const string Models = """
        namespace Sample;

        public class Item : System.ComponentModel.INotifyPropertyChanged
        {
            public event System.ComponentModel.PropertyChangedEventHandler? PropertyChanged;
            public string Name { get; set; } = "";
            public void Touch() => PropertyChanged?.Invoke(this, new(nameof(Name)));
        }

        public sealed class Special : Item
        {
        }

        public sealed class Ask<TIn, TOut>
        {
            public System.IDisposable RegisterHandler<T>(System.Func<AskContext<TIn, TOut>, System.IObservable<T>> handler) => null!;
        }

        public sealed class AskContext<TIn, TOut>
        {
            public TIn Input { get; } = default!;
            public void SetOutput(TOut output) { }
        }

        public sealed class Choice
        {
            public Choice() { }
            public Choice(Item item) => Result = item.Name;
            public Choice(Item item, int count) => Result = item.Name + count;
            private Choice(int count) => Result = count.ToString();
            public string Result { get; } = "";
        }

        public sealed class Unshown
        {
            public Unshown(Item item) { }
        }

        public sealed class Shows
        {
            public static string Text(int count) => count.ToString();
            public static bool Filled(string text) => text.Length > 0;
            public static void Nothing(int count) { }
            public static void Seen(object value) { }
            public static string Named(Item item) => "";
            public static string Pair(int first, int second) => "";
            public static string Generic<T>(T value) => "";
            private static string Hidden(int count) => Hidden(count);
            public static string ByRef(ref int count) => "";
            public string Instance(int count) => "";
        }

        public sealed class Node
        {
            public string Title { get; } = "";
            public int Count { get; }
            public int? Size { get; }
            public Item? Owner { get; }
            public Node[] Children { get; } = [];
            public string[] Names { get; } = [];
            public bool IsExpanded { get; set; }
            public bool IsFixed { get; }
        }

        public sealed class ItemCommand : System.Windows.Input.ICommand
        {
            public event System.EventHandler? CanExecuteChanged { add { } remove { } }
            public bool CanExecute(object? parameter) => true;
            public void Execute(object? parameter) { }
            public void Execute(Item item) { }
        }

        public enum Mode
        {
            Plain,
            Bold,
        }

        public sealed class ModeCommand : System.Windows.Input.ICommand
        {
            public event System.EventHandler? CanExecuteChanged { add { } remove { } }
            public bool CanExecute(object? parameter) => true;
            public void Execute(object? parameter) { }
            public void Execute(Mode mode) { }
        }

        public class ExecuteBase
        {
            public int Execute { get; }
        }

        public sealed class HiddenCommand : ExecuteBase, System.Windows.Input.ICommand
        {
            public event System.EventHandler? CanExecuteChanged { add { } remove { } }
            public bool CanExecute(object? parameter) => true;
            public new void Execute(object? parameter) { }
            public void Execute() { }
        }

        public sealed class ResultCommand : System.Windows.Input.ICommand, System.IObservable<int>
        {
            public event System.EventHandler? CanExecuteChanged { add { } remove { } }
            public bool CanExecute(object? parameter) => true;
            public void Execute(object? parameter) { }
            public System.IDisposable Subscribe(System.IObserver<int> observer) => null!;
        }

        public sealed class Wrong
        {
            public System.IDisposable RegisterHandler(int handler) => null!;
            public System.IDisposable RegisterHandler(System.Action handler) => null!;
            public System.IDisposable RegisterHandler(System.Func<int, int> handler) => null!;
            public System.IDisposable RegisterHandler(System.Action first, System.Action second) => null!;
            public System.IDisposable RegisterHandler(System.Func<HalfContext, System.IObservable<int>> handler) => null!;
            public System.IDisposable RegisterHandler(System.Func<NoInput, System.IObservable<int>> handler) => null!;
            public System.IDisposable RegisterHandler(System.Func<OutputProperty, System.IObservable<int>> handler) => null!;
        }

        public sealed class HalfContext
        {
            public int Input { get; }
            public void SetOutput(int first, int second) { }
        }

        public sealed class NoInput
        {
            public void SetOutput(int output) { }
        }

        public sealed class OutputProperty
        {
            public int Input { get; }
            public int SetOutput { get; }
        }

        public sealed class Odd
        {
            public int RegisterHandler { get; }
        }

        public sealed class Hub : System.ComponentModel.INotifyPropertyChanged
        {
            public event System.ComponentModel.PropertyChangedEventHandler? PropertyChanged;
            public System.Collections.ObjectModel.ObservableCollection<Item> Items { get; } = [];
            public Item? Current { get; set; }
            public int Index { get; set; }
            public System.Windows.Input.ICommand Go { get; } = null!;
            public string Plain { get; set; } = "";
            public bool Presenting { get; set; }
            public byte[]? Picture { get; set; }
            public Ask<Item, bool> Asked { get; } = new();
            public Ask<Choice, string> Chosen { get; } = new();
            public Ask<Item, Item> Echoed { get; } = new();
            public Ask<Item, int> Counted { get; } = new();
            public Ask<object, string[]> Files { get; } = new();
            public Ask<string, string> Saved { get; } = new();
            public Ask<object, int> Numbered { get; } = new();
            public Ask<HyperPresentation.Windowing.Windows.FilePickerRequest, string[]> Requested { get; } = new();
            public Ask<object, string> Named { get; } = new();
            public Hub? Parent { get; set; }
            public Item? Fixed { get; }
            public string Field = "";
            public ItemCommand CloseItem { get; } = new();
            public ResultCommand Produce { get; } = new();
            public ModeCommand Pick { get; } = new();
            public HiddenCommand Hidden { get; } = new();
            public Wrong Broken { get; } = new();
            public Odd OddOne { get; } = new();
            public Ask<Item, bool> AskedField = new();
            public Ask<Item, string> Strict { get; } = new();
            public Ask<Item, string?> Prompted { get; } = new();
            public Ask<Item, Choice?> Wrapped { get; } = new();
            public Node[] Nodes { get; } = [];
            public System.IObservable<Item> Found { get; } = null!;
            public System.Collections.Generic.IAsyncEnumerable<Item> Slow { get; } = null!;
            public static string[] Choices { get; } = [];
            public static string Shared = "";
            public static Item? SharedItem { get; set; }
            public Ask<string, bool> Copied { get; } = new();
            public Ask<string, int> CopiedQuietly { get; } = new();
            public Node? Picked { get; set; }
            public Node? FixedNode { get; }
            public void Close(Item item) => PropertyChanged?.Invoke(this, new(nameof(Current)));
            public void MoveItem(int fromIndex, int toIndex) => PropertyChanged?.Invoke(this, new(nameof(Current)));
            public void MoveTo(Item item, long toIndex) => PropertyChanged?.Invoke(this, new(nameof(Current)));
            public void Swap(int left, int toIndex) => PropertyChanged?.Invoke(this, new(nameof(Current)));
            public void Trade(ref int fromIndex, int toIndex) => PropertyChanged?.Invoke(this, new(nameof(Current)));
        }
        """;

    /// <summary>The layout of one item.</summary>
    internal const string ItemLayout = """{ "class": "Sample.ItemView", "viewModel": "Sample.Item", "root": { "type": "TabPage", "header": { "bind": "Name" } } }""";

    /// <summary>The layout of a special item.</summary>
    internal const string SpecialLayout = """{ "class": "Sample.SpecialView", "viewModel": "Sample.Special", "root": { "type": "TabPage", "header": { "bind": "Name" } } }""";

    /// <summary>The layout of a choice, shown as a dialog.</summary>
    internal const string ChoiceLayout = """{ "class": "Sample.ChoiceView", "viewModel": "Sample.Choice", "root": { "type": "Dialog" } }""";

    /// <summary>Wraps a root element and interactions in a layout of the class Sample.HubView bound to Sample.Hub.</summary>
    /// <param name="root">The root element's JSON.</param>
    /// <param name="interactions">The interactions' JSON.</param>
    /// <returns>The layout.</returns>
    internal static string Hub(string root, string interactions) =>
        $$"""{ "class": "Sample.HubView", "viewModel": "Sample.Hub", "interactions": {{interactions}}, "root": {{root}} }""";

    /// <summary>Puts the hub layout beside the item, special item and choice layouts.</summary>
    /// <param name="hub">The hub layout.</param>
    /// <returns>The layouts.</returns>
    internal static ImmutableArray<AdditionalText> Files(string hub) =>
    [
        new LayoutText(HubPath, hub),
        new LayoutText("/project/Views/Item.ui.json", ItemLayout),
        new LayoutText("/project/Views/Special.ui.json", SpecialLayout),
        new LayoutText("/project/Views/Choice.ui.json", ChoiceLayout),
    ];
}
