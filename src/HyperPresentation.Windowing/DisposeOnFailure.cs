// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Windowing;

/// <summary>
/// Runs the steps that finish making something, disposing what was already made when a step throws, so a constructor or factory that
/// fails part way leaks nothing.
/// </summary>
public static class DisposeOnFailure
{
    /// <summary>Runs a step that makes a value from an owned object, disposing the object when the step throws.</summary>
    /// <typeparam name="TOwned">The type of the object.</typeparam>
    /// <typeparam name="TResult">The type of the value.</typeparam>
    /// <param name="owned">The object, which the caller keeps when the step succeeds.</param>
    /// <param name="make">The step.</param>
    /// <returns>What the step made.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="owned"/> or <paramref name="make"/> is <see langword="null"/>.</exception>
    public static TResult Make<TOwned, TResult>(TOwned owned, Func<TOwned, TResult> make)
        where TOwned : IDisposable
    {
        ArgumentNullException.ThrowIfNull(make);
        return Make(owned, make, static (value, step) => step(value));
    }

    /// <summary>Runs a step that makes a value from an owned object and some state, disposing the object when the step throws.</summary>
    /// <typeparam name="TOwned">The type of the object.</typeparam>
    /// <typeparam name="TState">The type of the state.</typeparam>
    /// <typeparam name="TResult">The type of the value.</typeparam>
    /// <param name="owned">The object, which the caller keeps when the step succeeds.</param>
    /// <param name="state">The state the step needs.</param>
    /// <param name="make">The step.</param>
    /// <returns>What the step made.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="owned"/> or <paramref name="make"/> is <see langword="null"/>.</exception>
    public static TResult Make<TOwned, TState, TResult>(TOwned owned, TState state, Func<TOwned, TState, TResult> make)
        where TOwned : IDisposable
    {
        ArgumentNullException.ThrowIfNull(owned);
        ArgumentNullException.ThrowIfNull(make);
        try
        {
            return make(owned, state);
        }
        catch
        {
            owned.Dispose();
            throw;
        }
    }

    /// <summary>Runs a step on an owned object, disposing the object when the step throws.</summary>
    /// <typeparam name="TOwned">The type of the object.</typeparam>
    /// <param name="owned">The object, which the caller keeps when the step succeeds.</param>
    /// <param name="step">The step.</param>
    /// <returns>The object, once the step has run on it.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="owned"/> or <paramref name="step"/> is <see langword="null"/>.</exception>
    public static TOwned Run<TOwned>(TOwned owned, Action<TOwned> step)
        where TOwned : IDisposable
    {
        ArgumentNullException.ThrowIfNull(step);
        return Make(owned, step, static (value, action) =>
        {
            action(value);
            return value;
        });
    }
}
