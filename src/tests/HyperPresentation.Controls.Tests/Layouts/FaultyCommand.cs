// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Input;

namespace HyperPresentation.Controls.Tests.Layouts;

/// <summary>A command that fails when asked whether it can run, or when run.</summary>
public sealed class FaultyCommand : ICommand
{
    /// <inheritdoc/>
    public event EventHandler? CanExecuteChanged
    {
        add
        {
        }

        remove
        {
        }
    }

    /// <summary>Gets or sets a value indicating whether asking if it can run fails.</summary>
    public bool FailsToAnswer { get; set; }

    /// <inheritdoc/>
    public bool CanExecute(object? parameter) => FailsToAnswer ? throw new InvalidOperationException("No answer.") : true;

    /// <inheritdoc/>
    public void Execute(object? parameter) => throw new InvalidOperationException("Failed to run.");
}
