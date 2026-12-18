// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Testing;
using HyperPresentation.Text.Fonts;

namespace HyperPresentation.Text.Tests;

/// <summary>Gives the font format exception any message and any inner exception.</summary>
public sealed class FontFormatExceptionFuzzTests
{
    /// <summary>Verifies the exception keeps any message and is a format exception that can be caught as one.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyMessage_IsKeptAndCaughtAsAFormatException()
    {
        var cases = new CaseCount();
        FuzzValues.Text.Where(static text => text is not null).Sample(
            text =>
            {
                _ = cases.Add();
                var exception = new FontFormatException(text!);
                try
                {
                    throw exception;
                }
                catch (FormatException caught)
                {
                    return ReferenceEquals(caught, exception) && caught.Message == text && caught.InnerException is null;
                }
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Verifies the exception keeps any message with its inner exception, and the one made with no message still has a message.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyMessageAndInnerException_AreKept()
    {
        var cases = new CaseCount();
        FuzzValues.Text.Where(static text => text is not null).Sample(
            text =>
            {
                _ = cases.Add();
                var inner = new InvalidDataException(text);
                var exception = new FontFormatException(text!, inner);
                return exception.Message == text && ReferenceEquals(exception.InnerException, inner) && new FontFormatException().Message.Length > 0;
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }
}
