// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.CocoaWindowRun;

/// <summary>Runs one step of the window run and writes its line: the step's name, then <c>ok</c> or <c>failed</c> with the reason.</summary>
internal static class CheckReport
{
    /// <summary>Runs a step.</summary>
    /// <typeparam name="TState">The kind of state the step reads.</typeparam>
    /// <param name="report">Receives the step's line.</param>
    /// <param name="name">The step's name, which the test looks for.</param>
    /// <param name="state">What the step needs.</param>
    /// <param name="step">The step; it returns <see langword="true"/> when it worked.</param>
    /// <returns><see langword="true"/> when the step worked.</returns>
    internal static bool Step<TState>(TextWriter report, string name, TState state, Func<TState, bool> step)
    {
        bool worked;
        try
        {
            worked = step(state);
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            // A step that throws is a failed step; the run goes on so the report shows every other result.
            report.WriteLine($"{name}: failed ({exception.GetType().Name}: {exception.Message})");
            return false;
        }

        report.WriteLine($"{name}: {(worked ? "ok" : "failed")}");
        return worked;
    }
}
