// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Input;
using BenchmarkDotNet.Attributes;
using HyperPresentation.Controls.Binding;
using HyperPresentation.Controls.Elements;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.Benchmarks;

/// <summary>
/// Measures building a small form with the fluent methods against writing the same code by hand: elements and settings alone, and
/// with a two-way binding, a handler and a command.
/// </summary>
public class FluentBuildBenchmarks
{
    /// <summary>The width set.</summary>
    private const int Wide = 120;

    /// <summary>The space between rows.</summary>
    private const int Gap = 4;

    /// <summary>The most subscriptions one build holds.</summary>
    private const int Held = 8;

    /// <summary>The text of the button.</summary>
    private const string Caption = "Save";

    /// <summary>The subscriptions of the form being built, emptied after each build.</summary>
    private readonly List<IDisposable> _bindings = [with(Held)];

    /// <summary>The source of the field's text.</summary>
    private readonly Signal<string> _text = new();

    /// <summary>The source of the button's command.</summary>
    private readonly Signal<ICommand?> _commands = new();

    /// <summary>Hears the user's changes.</summary>
    private readonly Action<string> _write = static _ => { };

    /// <summary>Builds the form by hand.</summary>
    /// <returns>The number of rows.</returns>
    [Benchmark(Baseline = true)]
    public int Direct()
    {
        using var column = new Column { Spacing = Gap };
        var button = new Button { Text = Caption, Width = Wide };
        column.Add(new Label { Text = Caption });
        column.Add(new TextField { Width = Wide });
        column.Add(button);
        return column.Children.Count;
    }

    /// <summary>Builds the form with the fluent methods.</summary>
    /// <returns>The number of rows.</returns>
    [Benchmark]
    public int Fluent()
    {
        using var column = new Column().Spacing(Gap).Children(
            new Label().Text(Caption),
            new TextField().Width(Wide),
            new Button().Text(Caption).Width(Wide));
        return column.Children.Count;
    }

    /// <summary>Builds the bound form by hand.</summary>
    /// <returns>The number of subscriptions.</returns>
    [Benchmark]
    public int DirectBound()
    {
        using var column = new Column { Spacing = Gap };
        var field = new TextField();
        var button = new Button { Text = Caption };
        _bindings.Add(_text.SubscribeSafe(value => field.Text = value, Rethrow));
        _bindings.Add(field.TextChanged.SubscribeSafe(_write, Rethrow));
        _bindings.Add(button.Clicked.SubscribeSafe(Ignore, Rethrow));
        _bindings.Add(CommandBindings.Bind(button, button.Clicked, _commands, (Func<RxVoid, object?>)(static _ => null), Rethrow));
        column.Add(field);
        column.Add(button);
        return Release();
    }

    /// <summary>Builds the bound form with the fluent methods.</summary>
    /// <returns>The number of subscriptions.</returns>
    [Benchmark]
    public int FluentBound()
    {
        using var column = new Column().Spacing(Gap).Children(
            new TextField().BindText(_text, _write, Rethrow, _bindings),
            new Button().Text(Caption).OnClicked(Ignore, Rethrow, _bindings).ClickedCommand(_commands, Rethrow, _bindings));
        return Release();
    }

    /// <summary>Does nothing with a press.</summary>
    /// <param name="pressed">The press.</param>
    private static void Ignore(RxVoid pressed)
    {
        // Only the subscription is measured.
    }

    /// <summary>Passes a binding's error on.</summary>
    /// <param name="error">The error.</param>
    /// <exception cref="InvalidOperationException">Always.</exception>
    private static void Rethrow(Exception error) => throw new InvalidOperationException("A binding failed.", error);

    /// <summary>Ends the form's subscriptions.</summary>
    /// <returns>The number ended.</returns>
    private int Release()
    {
        var count = _bindings.Count;
        foreach (var binding in _bindings)
        {
            binding.Dispose();
        }

        _bindings.Clear();
        return count;
    }
}
