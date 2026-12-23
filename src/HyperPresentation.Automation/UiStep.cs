// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Automation;

/// <summary>
/// A step a test asked for: tried each time the window comes to rest, until it goes ahead, fails, is cancelled or runs out of time.
/// A step that gave the window input ends once the window has come to rest again, so what the test reads next is what the input left.
/// </summary>
/// <typeparam name="TResult">The type of what the step gives back.</typeparam>
/// <remarks>Internal: the way steps are tried is not part of what a test depends on.</remarks>
[DebuggerDisplay("UiStep: {_what}, {_memo.Reason}")]
internal sealed class UiStep<TResult> : IUiStep
{
    /// <summary>The task the test awaits.</summary>
    private readonly TaskCompletionSource<TResult> _done;

    /// <summary>The longest the step waits.</summary>
    private readonly TimeSpan _timeout;

    /// <summary>What the step remembers between tries.</summary>
    private readonly UiStepMemo _memo = new();

    /// <summary>The page.</summary>
    private readonly UiPage _page;

    /// <summary>What the step does, for a message.</summary>
    private readonly string _what;

    /// <summary>One try of the step.</summary>
    private readonly UiAttempt<TResult> _attempt;

    /// <summary>When the step was asked for.</summary>
    private readonly long _started = Stopwatch.GetTimestamp();

    /// <summary>Ends the step when the test cancels it.</summary>
    private readonly CancellationTokenRegistration _cancellation;

    /// <summary>What a step that gave its input gives back once the window is at rest.</summary>
    private TResult _result = default!;

    /// <summary>Initializes a new instance of the <see cref="UiStep{TResult}"/> class.</summary>
    /// <param name="page">The page.</param>
    /// <param name="what">What the step does, for a message.</param>
    /// <param name="attempt">One try of the step.</param>
    /// <param name="timeout">The longest the step waits.</param>
    /// <param name="done">Ended with the step, for whoever awaits it.</param>
    /// <param name="cancellationToken">Cancels the step.</param>
    internal UiStep(UiPage page, string what, UiAttempt<TResult> attempt, TimeSpan timeout, TaskCompletionSource<TResult> done, CancellationToken cancellationToken)
    {
        _page = page;
        _what = what;
        _attempt = attempt;
        _timeout = timeout;
        _done = done;
        _cancellation = cancellationToken.UnsafeRegister(static (state, token) => ((TaskCompletionSource<TResult>)state!).TrySetCanceled(token), _done);
    }

    /// <summary>Gets the task that ends with the step.</summary>
    internal Task<TResult> Task => _done.Task;

    /// <inheritdoc/>
    public bool Run()
    {
        if (_done.Task.IsCompleted)
        {
            return End();
        }

        if (_page.IsAtRest && (_memo.HasActed || Try()))
        {
            _ = _done.TrySetResult(_result);
            return End();
        }

        if (_done.Task.IsCompleted)
        {
            return End();
        }

        if (Stopwatch.GetElapsedTime(_started) < _timeout)
        {
            return false;
        }

        _ = _done.TrySetException(new TimeoutException(UiPage.TimeoutMessage(_timeout, _what, _memo.Reason, _page.Unrest)));
        return End();
    }

    /// <inheritdoc/>
    public void Fail(Exception failure)
    {
        _ = _done.TrySetException(failure);
        _ = End();
    }

    /// <summary>Tries the step once.</summary>
    /// <returns><see langword="true"/> when the step has its result and the window is at rest.</returns>
    private bool Try()
    {
        UiOutcome outcome;
        try
        {
            outcome = _attempt(_memo, out _result);
        }
        catch (Exception failure) when (UiFailures.IsReportable(failure))
        {
            _ = _done.TrySetException(failure);
            return false;
        }

        if (outcome == UiOutcome.Acted)
        {
            _memo.HasActed = true;
            _memo.Reason = "the window has not come to rest";
            return _page.IsAtRest;
        }

        return outcome == UiOutcome.Done;
    }

    /// <summary>Stops listening for the test's cancellation.</summary>
    /// <returns><see langword="true"/>.</returns>
    private bool End()
    {
        _cancellation.Dispose();
        return true;
    }
}
