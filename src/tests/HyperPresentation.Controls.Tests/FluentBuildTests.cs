// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Input;
using CsCheck;
using HyperPresentation.Controls.Elements;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks building elements in code with their fluent methods.</summary>
public sealed class FluentBuildTests
{
    /// <summary>A width to set.</summary>
    private const int Wide = 120;

    /// <summary>A second width.</summary>
    private const int Wider = 200;

    /// <summary>The number of generated sequences.</summary>
    private const int Iterations = 200;

    /// <summary>The longest sequence of values.</summary>
    private const int Longest = 20;

    /// <summary>The number of children given.</summary>
    private const int Both = 2;

    /// <summary>The label used.</summary>
    private const string Caption = "Save";

    /// <summary>Verifies setters and children give the same tree direct construction does.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SettersAndChildren_BuildTheTree()
    {
        var button = new Button().Text(Caption).Width(Wide).IsEnabled(false);
        var label = new Label().Text(Caption);
        using var column = new Column().Spacing(1).Children(button, label);

        await Assert.That(button.Text).IsEqualTo(Caption);
        await Assert.That(button.Width).IsEqualTo(Wide);
        await Assert.That(button.IsEnabled).IsFalse();
        await Assert.That(column.Spacing).IsEqualTo(1);
        await Assert.That(column.Children.Count).IsEqualTo(Both);
        await Assert.That(column.Children[1]).IsSameReferenceAs(label);
    }

    /// <summary>Verifies bindings follow the source, write the user's changes and end with the bag.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Bindings_FollowTheSourceUntilDisposed()
    {
        var bag = new List<IDisposable>();
        using var widths = new Signal<double>();
        using var texts = new Signal<string>();
        var written = new List<string>();
        using var field = new TextField().BindWidth(widths, Fail, bag).BindText(texts, written.Add, Fail, bag);

        widths.OnNext(Wide);
        texts.OnNext(Caption);
        var width = field.Width;
        var text = field.Text;
        foreach (var binding in bag)
        {
            binding.Dispose();
        }

        widths.OnNext(Wider);

        await Assert.That(width).IsEqualTo(Wide);
        await Assert.That(text).IsEqualTo(Caption);
        await Assert.That(field.Width).IsEqualTo(Wide);
    }

    /// <summary>Verifies a handler hears a signal and a command runs from it, disabling the element while it cannot.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Signals_ReachHandlersAndCommands()
    {
        var bag = new List<IDisposable>();
        var heard = 0;
        var command = new CountingCommand();
        using var commands = new Signal<ICommand?>();
        using var button = new Button()
            .OnClicked(_ => heard++, Fail, bag)
            .ClickedCommand(commands, Fail, bag);

        commands.OnNext(command);
        button.Click();
        command.Refuse();
        var enabled = button.IsEnabled;
        foreach (var binding in bag)
        {
            binding.Dispose();
        }

        await Assert.That(heard).IsEqualTo(1);
        await Assert.That(command.Runs).IsEqualTo(1);
        await Assert.That(enabled).IsFalse();
    }

    /// <summary>Verifies a command given directly runs from the signal.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task CommandGivenDirectly_Runs()
    {
        var bag = new List<IDisposable>();
        var command = new CountingCommand();
        using var button = new Button().ClickedCommand(command, Fail, bag);

        button.Click();
        foreach (var binding in bag)
        {
            binding.Dispose();
        }

        await Assert.That(command.Runs).IsEqualTo(1);
    }

    /// <summary>Verifies a bound property always shows the source's latest value, whatever the order of values.</summary>
    [Test]
    public void AnyValues_LeaveTheLatestShown() =>
        Gen.Select(Gen.String.Array[1, Longest], Gen.Double[0, Wider].Array[1, Longest]).Sample(
            static (texts, widths) =>
            {
                var bag = new List<IDisposable>();
                using var text = new Signal<string>();
                using var width = new Signal<double>();
                using var label = new Label().BindText(text, Fail, bag).BindWidth(width, Fail, bag);
                foreach (var value in texts)
                {
                    text.OnNext(value);
                }

                foreach (var value in widths)
                {
                    width.OnNext(value);
                }

                var shown = label.Text == texts[^1] && BitConverter.DoubleToInt64Bits(label.Width) == BitConverter.DoubleToInt64Bits(widths[^1]);
                foreach (var binding in bag)
                {
                    binding.Dispose();
                }

                return shown;
            },
            iter: Iterations);

    /// <summary>Fails the test with an error from a binding.</summary>
    /// <param name="error">The error.</param>
    /// <exception cref="InvalidOperationException">Always.</exception>
    private static void Fail(Exception error) => throw new InvalidOperationException("A binding failed.", error);

    /// <summary>A command that counts its runs and can be made to refuse.</summary>
    private sealed class CountingCommand : ICommand
    {
        /// <summary>Whether it runs.</summary>
        private bool _can = true;

        /// <inheritdoc/>
        public event EventHandler? CanExecuteChanged;

        /// <summary>Gets the number of runs.</summary>
        public int Runs { get; private set; }

        /// <inheritdoc/>
        public bool CanExecute(object? parameter) => _can;

        /// <inheritdoc/>
        public void Execute(object? parameter) => Runs++;

        /// <summary>Makes the command refuse and says so.</summary>
        public void Refuse()
        {
            _can = false;
            CanExecuteChanged?.Invoke(this, EventArgs.Empty);
        }
    }
}
