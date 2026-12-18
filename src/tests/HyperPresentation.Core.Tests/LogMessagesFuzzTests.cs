// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Core.Diagnostics;
using HyperPresentation.Testing;
using Microsoft.Extensions.Logging;

namespace HyperPresentation.Core.Tests;

/// <summary>Checks that every message the UI layers log is written once, at its level and with its failure, whatever the text.</summary>
public sealed class LogMessagesFuzzTests
{
    /// <summary>Fuzzes <see cref="LogMessages.Failed"/>: any action and failure give one error entry that names the action and carries the failure.</summary>
    [Test]
    [Category("Fuzz")]
    public void Failed_AnyActionAndFailure_WritesOneErrorEntry() =>
        Gen.Select(FuzzValues.Text, Gen.String).Sample(
            static (action, reason) =>
            {
                var logger = new RecordingLogger();
                var failure = new InvalidOperationException(reason);

                LogMessages.Failed(logger, failure, action ?? string.Empty);

                var entry = logger.Entries.Single();
                if (entry.Level != LogLevel.Error || entry.Exception != failure || entry.Message != $"{action} failed.")
                {
                    throw new InvalidOperationException("The failure was not logged as an error that names the action.");
                }
            },
            iter: FuzzCounts.Iterations);

    /// <summary>Fuzzes <see cref="LogMessages.SignalFailed"/> and the handler <see cref="LogMessages.SignalFailures"/> makes: any failure gives one error entry carrying it.</summary>
    [Test]
    [Category("Fuzz")]
    public void SignalFailed_AnyFailure_WritesOneErrorEntryEitherWay() =>
        Gen.String.Sample(
            static reason =>
            {
                var direct = new RecordingLogger();
                var handled = new RecordingLogger();
                var failure = new InvalidOperationException(reason);

                LogMessages.SignalFailed(direct, failure);
                LogMessages.SignalFailures(handled)(failure);

                var first = direct.Entries;
                if (first.Length != 1 || handled.Entries.Length != 1 || first[0] != handled.Entries[0] || first[0].Level != LogLevel.Error || first[0].Exception != failure)
                {
                    throw new InvalidOperationException("A failure that ended a subscription was not logged once as an error.");
                }
            },
            iter: FuzzCounts.Iterations);

    /// <summary>Fuzzes <see cref="LogMessages.CarriedOn"/>: any problem, with or without a failure, gives one warning that says the problem.</summary>
    [Test]
    [Category("Fuzz")]
    public void CarriedOn_AnyProblem_WritesOneWarningWithItsText() =>
        Gen.Select(FuzzValues.Text, Gen.Bool).Sample(
            static (problem, withFailure) =>
            {
                var logger = new RecordingLogger();
                var failure = withFailure ? new InvalidOperationException(problem) : null;

                LogMessages.CarriedOn(logger, failure, problem ?? string.Empty);

                var entry = logger.Entries.Single();
                if (entry.Level != LogLevel.Warning || entry.Exception != failure || entry.Message != (problem ?? string.Empty))
                {
                    throw new InvalidOperationException("The problem was not logged as a warning with its text.");
                }
            },
            iter: FuzzCounts.Iterations);
}
