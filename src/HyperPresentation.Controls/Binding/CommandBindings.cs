// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Input;
using HyperPresentation.Controls.Elements;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Disposables;

namespace HyperPresentation.Controls.Binding;

/// <summary>
/// Links an element's signal to an <see cref="ICommand"/> for the code a JSON layout generates: each value of the signal runs the
/// command when it can run, and the element is enabled only while it can. The command can come from a binding path, so it follows
/// the view model the path gives.
/// </summary>
public static class CommandBindings
{
    /// <summary>Links a signal to a command, passing each run a parameter made from the signal's value.</summary>
    /// <typeparam name="T">The type of the signal's values.</typeparam>
    /// <param name="element">The element enabled while the command can run.</param>
    /// <param name="signal">The signal that runs the command.</param>
    /// <param name="commands">The command, or <see langword="null"/> while there is none.</param>
    /// <param name="parameter">Makes the command's parameter from a value of the signal; pass a <see langword="static"/> lambda.</param>
    /// <param name="onError">Takes a failure of the signal, the command source, or a run.</param>
    /// <returns>The link; dispose it to end it.</returns>
    public static IDisposable Bind<T>(IElement element, IObservable<T> signal, IObservable<ICommand?> commands, Func<T, object?> parameter, Action<Exception> onError)
    {
        ArgumentNullException.ThrowIfNull(element);
        ArgumentNullException.ThrowIfNull(signal);
        ArgumentNullException.ThrowIfNull(commands);
        ArgumentNullException.ThrowIfNull(parameter);
        ArgumentNullException.ThrowIfNull(onError);
        var link = new CommandLink(element, onError);
        return new MultipleDisposable { link, commands.SubscribeSafe(link.Follow, onError), signal.SubscribeSafe(value => link.Run(parameter(value)), onError) };
    }

    /// <summary>Links a signal to a command, passing each run the latest value of a bound parameter.</summary>
    /// <typeparam name="T">The type of the signal's values.</typeparam>
    /// <param name="element">The element enabled while the command can run.</param>
    /// <param name="signal">The signal that runs the command.</param>
    /// <param name="commands">The command, or <see langword="null"/> while there is none.</param>
    /// <param name="parameters">The parameter's values.</param>
    /// <param name="onError">Takes a failure of a source or a run.</param>
    /// <returns>The link; dispose it to end it.</returns>
    public static IDisposable Bind<T>(IElement element, IObservable<T> signal, IObservable<ICommand?> commands, IObservable<object?> parameters, Action<Exception> onError)
    {
        ArgumentNullException.ThrowIfNull(element);
        ArgumentNullException.ThrowIfNull(signal);
        ArgumentNullException.ThrowIfNull(commands);
        ArgumentNullException.ThrowIfNull(parameters);
        ArgumentNullException.ThrowIfNull(onError);
        var link = new CommandLink(element, onError);
        return new MultipleDisposable
        {
            link,
            commands.SubscribeSafe(link.Follow, onError),
            parameters.SubscribeSafe(link.Choose, onError),
            signal.SubscribeSafe(_ => link.Run(link.Parameter), onError),
        };
    }
}
