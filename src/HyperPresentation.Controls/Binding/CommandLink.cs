// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using HyperPresentation.Controls.Elements;

namespace HyperPresentation.Controls.Binding;

/// <summary>The state of one element's link to a command: the command followed now and the parameter its runs take.</summary>
[DebuggerDisplay("CommandLink: {Command}")]
public sealed class CommandLink : IDisposable
{
    /// <summary>The element enabled while the command can run.</summary>
    private readonly IElement _element;

    /// <summary>Takes a failed run.</summary>
    private readonly Action<Exception> _onError;

    /// <summary>Initializes a new instance of the <see cref="CommandLink"/> class.</summary>
    /// <param name="element">The element enabled while the command can run.</param>
    /// <param name="onError">Takes a failed run.</param>
    public CommandLink(IElement element, Action<Exception> onError)
    {
        ArgumentNullException.ThrowIfNull(element);
        ArgumentNullException.ThrowIfNull(onError);
        _element = element;
        _onError = onError;

        // Until a command is followed nothing can run, so the element starts disabled.
        Refresh();
    }

    /// <summary>Gets the command followed now, or <see langword="null"/>.</summary>
    public ICommand? Command { get; private set; }

    /// <summary>Gets the parameter the next run takes and whether the command can run is asked with.</summary>
    public object? Parameter { get; private set; }

    /// <summary>Follows a new command, or none, and enables the element while it can run.</summary>
    /// <param name="command">The command.</param>
    public void Follow(ICommand? command)
    {
        if (!ReferenceEquals(command, Command))
        {
            Leave();
            Command = command;
            if (command is not null)
            {
                command.CanExecuteChanged += OnCanExecuteChanged;
            }
        }

        // Refreshed even for the same command, so a path that first gives no command disables the element at once.
        Refresh();
    }

    /// <summary>Takes a new parameter and asks again whether the command can run with it.</summary>
    /// <param name="parameter">The parameter.</param>
    public void Choose(object? parameter)
    {
        Parameter = parameter;
        Refresh();
    }

    /// <summary>Runs the command with a parameter when it can run with it.</summary>
    /// <param name="parameter">The parameter.</param>
    public void Run(object? parameter)
    {
        if (Command is not { } command)
        {
            return;
        }

        try
        {
            if (command.CanExecute(parameter))
            {
                command.Execute(parameter);
            }
        }
        catch (Exception failure)
        {
            _onError(failure);
        }
    }

    /// <summary>
    /// Enables the element while the command can run, and disables it while there is no command. A menu item with no command, such
    /// as a submenu's title or an entry of a menu built from view models that runs nothing, keeps the state its layout gives it.
    /// </summary>
    public void Refresh()
    {
        if (Command is null && _element is MenuItem)
        {
            return;
        }

        try
        {
            _element.IsEnabled = Command?.CanExecute(Parameter) ?? false;
        }
        catch (Exception failure)
        {
            _element.IsEnabled = false;
            _onError(failure);
        }
    }

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Dispose() => Leave();

    /// <summary>Stops following the command.</summary>
    private void Leave()
    {
        if (Command is { } command)
        {
            command.CanExecuteChanged -= OnCanExecuteChanged;
        }

        Command = null;
    }

    /// <summary>Asks again whether the command can run.</summary>
    /// <param name="sender">The command.</param>
    /// <param name="args">Nothing.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private void OnCanExecuteChanged(object? sender, EventArgs args) => Refresh();
}
