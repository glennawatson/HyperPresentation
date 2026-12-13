// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Binding;

/// <summary>A handler kept on the latest interaction a path gives.</summary>
/// <typeparam name="T">The interaction's type.</typeparam>
[DebuggerDisplay("InteractionRegistration: {Current}")]
public sealed class InteractionRegistration<T> : IDisposable
    where T : class
{
    /// <summary>Registers the handler on one interaction.</summary>
    private readonly Func<T, IDisposable> _register;

    /// <summary>Takes a failure.</summary>
    private readonly Action<Exception> _onError;

    /// <summary>The handler's registration on the current interaction, or <see langword="null"/>.</summary>
    private IDisposable? _handler;

    /// <summary>Initializes a new instance of the <see cref="InteractionRegistration{T}"/> class.</summary>
    /// <param name="register">Registers the handler on one interaction and gives the registration.</param>
    /// <param name="onError">Takes a failure of a registration.</param>
    public InteractionRegistration(Func<T, IDisposable> register, Action<Exception> onError)
    {
        ArgumentNullException.ThrowIfNull(register);
        ArgumentNullException.ThrowIfNull(onError);
        _register = register;
        _onError = onError;
    }

    /// <summary>Gets the interaction the handler is on, or <see langword="null"/>.</summary>
    public T? Current { get; private set; }

    /// <summary>Gets or sets the subscription to the path that gives the interactions, ended with the registration.</summary>
    internal IDisposable? Source { get; set; }

    /// <summary>Moves the handler to an interaction, unless it is already there.</summary>
    /// <param name="interaction">The interaction, or <see langword="null"/> for none.</param>
    public void Answer(T? interaction)
    {
        if (ReferenceEquals(interaction, Current))
        {
            return;
        }

        Clear();
        if (interaction is null)
        {
            return;
        }

        try
        {
            _handler = _register(interaction);
            Current = interaction;
        }
        catch (Exception failure)
        {
            _onError(failure);
        }
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        Source?.Dispose();
        Source = null;
        Clear();
    }

    /// <summary>Takes the handler off the current interaction.</summary>
    private void Clear()
    {
        var handler = _handler;
        _handler = null;
        Current = null;
        handler?.Dispose();
    }
}
