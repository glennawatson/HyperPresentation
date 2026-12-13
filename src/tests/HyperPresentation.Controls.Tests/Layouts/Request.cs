// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests.Layouts;

/// <summary>A view model's request for an answer, shaped as ReactiveUI's Interaction so a layout can answer it with a dialog.</summary>
/// <typeparam name="TInput">What the request carries.</typeparam>
/// <typeparam name="TOutput">The answer.</typeparam>
public sealed class Request<TInput, TOutput>
{
    /// <summary>Gets the handler, or <see langword="null"/>.</summary>
    public Func<RequestContext<TInput, TOutput>, IDisposable>? Handler { get; private set; }

    /// <summary>Registers the handler.</summary>
    /// <typeparam name="TAny">What the handler's observable gives.</typeparam>
    /// <param name="handler">The handler.</param>
    /// <returns>Removes the handler when disposed.</returns>
    public IDisposable RegisterHandler<TAny>(Func<RequestContext<TInput, TOutput>, IObservable<TAny>> handler)
    {
        Handler = context => handler(context).SubscribeSafe(static _ => { });
        return new Unregister(() => Handler = null);
    }

    /// <summary>Asks for an answer.</summary>
    /// <param name="input">What the request carries.</param>
    /// <returns>The context, which holds the answer once given, and the handler's subscription.</returns>
    public RequestContext<TInput, TOutput> Ask(TInput input)
    {
        var context = new RequestContext<TInput, TOutput>(input);
        context.Running = Handler?.Invoke(context);
        return context;
    }

    /// <summary>Runs an action when disposed.</summary>
    /// <param name="action">The action.</param>
    private sealed class Unregister(Action action) : IDisposable
    {
        /// <inheritdoc/>
        public void Dispose() => action();
    }
}
