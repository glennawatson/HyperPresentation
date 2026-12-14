// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Input;

namespace HyperPresentation.Controls.Tests.Layouts;

/// <summary>A command whose runs are recorded and that can be told it cannot run, with a typed run as ReactiveUI commands have.</summary>
/// <typeparam name="T">The parameter type its typed run takes.</typeparam>
public sealed class TestCommand<T> : ICommand
{
    /// <inheritdoc/>
    public event EventHandler? CanExecuteChanged;

    /// <summary>Gets the parameters of the runs, in order.</summary>
    public List<object?> Runs { get; } = [];

    /// <summary>Gets or sets a value indicating whether running the command fails.</summary>
    public bool Fails { get; set; }

    /// <summary>Gets how many runs failed.</summary>
    public int Failed { get; private set; }

    /// <summary>Gets or sets a value indicating whether the command can run.</summary>
    public bool CanRun
    {
        get;
        set
        {
            field = value;
            CanExecuteChanged?.Invoke(this, EventArgs.Empty);
        }
    } = true;

    /// <summary>Gets a value indicating whether anything follows whether it can run.</summary>
    public bool IsFollowed => CanExecuteChanged is not null;

    /// <inheritdoc/>
    public bool CanExecute(object? parameter) => CanRun;

    /// <inheritdoc/>
    public void Execute(object? parameter)
    {
        if (Fails)
        {
            Failed++;
            throw new InvalidOperationException("The command failed.");
        }

        Runs.Add(parameter);
    }

    /// <summary>Runs the command with a typed parameter.</summary>
    /// <param name="parameter">The parameter.</param>
    public void Execute(T parameter) => Runs.Add(parameter);
}
