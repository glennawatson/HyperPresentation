// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Windows.Input;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>A command that records the values it runs with and refuses one.</summary>
/// <param name="refused">The value it cannot run with.</param>
[DebuggerDisplay("RecordingCommand: {Ran.Count} runs")]
internal sealed class RecordingCommand(object? refused) : ICommand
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

    /// <summary>Gets the values the command ran with.</summary>
    internal List<object?> Ran { get; } = [];

    /// <inheritdoc/>
    public bool CanExecute(object? parameter) => !Equals(parameter, refused);

    /// <inheritdoc/>
    public void Execute(object? parameter) => Ran.Add(parameter);
}
