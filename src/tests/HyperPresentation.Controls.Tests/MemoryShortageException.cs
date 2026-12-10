// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Tests;

/// <summary>
/// A failure that the code treats as the process failing, as running out of memory is. It derives from
/// <see cref="OutOfMemoryException"/> because that type is what marks a failure as fatal, and the analyzers forbid throwing the
/// runtime's own instance.
/// </summary>
internal sealed class MemoryShortageException : OutOfMemoryException
{
    /// <summary>Initializes a new instance of the <see cref="MemoryShortageException"/> class.</summary>
    public MemoryShortageException()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="MemoryShortageException"/> class.</summary>
    /// <param name="message">The message.</param>
    public MemoryShortageException(string message)
        : base(message)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="MemoryShortageException"/> class.</summary>
    /// <param name="message">The message.</param>
    /// <param name="innerException">The inner failure.</param>
    public MemoryShortageException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
