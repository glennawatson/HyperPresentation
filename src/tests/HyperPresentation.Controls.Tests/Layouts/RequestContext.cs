// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Tests.Layouts;

/// <summary>One ask of a <see cref="Request{TInput, TOutput}"/>: what it carries and the answer given.</summary>
/// <typeparam name="TInput">What the request carries.</typeparam>
/// <typeparam name="TOutput">The answer.</typeparam>
/// <param name="input">The input of this ask.</param>
public sealed class RequestContext<TInput, TOutput>(TInput input)
{
    /// <summary>Gets what the request carries.</summary>
    public TInput Input { get; } = input;

    /// <summary>Gets the answer, once given.</summary>
    public TOutput? Output { get; private set; }

    /// <summary>Gets a value indicating whether an answer was given.</summary>
    public bool IsAnswered { get; private set; }

    /// <summary>Gets or sets the handler's subscription.</summary>
    public IDisposable? Running { get; set; }

    /// <summary>Gives the answer.</summary>
    /// <param name="output">The answer.</param>
    public void SetOutput(TOutput output)
    {
        Output = output;
        IsAnswered = true;
    }
}
