// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.KeyBindings;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Fuzzes <see cref="KeyBindingFormatException"/> with any messages and places.</summary>
public sealed class KeyBindingFormatExceptionFuzzTests
{
    /// <summary>Verifies that each way of making one keeps what was said and where.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Constructors_AnyMessage_KeepWhatWasSaid()
    {
        var checkedCases = 0;
        Gen.Select(Gen.String, Gen.Int, Gen.Int, Gen.String).Sample(
            (message, line, column, action) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var error = new KeyBindingError(message, line, column, action);
                var inner = new InvalidOperationException(message);
                var placed = new KeyBindingFormatException(error);
                var plain = new KeyBindingFormatException(message);
                var wrapped = new KeyBindingFormatException(message, inner);
                var bare = new KeyBindingFormatException();
                return placed.Error == error && placed.Message == error.ToString() && plain.Error.Message == message && plain.Error.Line == 0
                    && wrapped.Message == message && wrapped.InnerException == inner && wrapped.Error.Message == message && bare.Error.Message.Length > 0;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }
}
