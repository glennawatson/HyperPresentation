// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.KeyBindings;

/// <summary>The exception thrown when a <c>.key.json</c> file is not valid. It derives from <see cref="FormatException"/>, as the .NET exception contract asks.</summary>
[DebuggerDisplay("KeyBindingFormatException: {Message}")]
public sealed class KeyBindingFormatException : FormatException
{
    /// <summary>Initializes a new instance of the <see cref="KeyBindingFormatException"/> class.</summary>
    public KeyBindingFormatException()
        : this(new KeyBindingError("The key binding file is not valid.", 0, 0, string.Empty))
    {
    }

    /// <summary>Initializes a new instance of the <see cref="KeyBindingFormatException"/> class.</summary>
    /// <param name="message">The message.</param>
    public KeyBindingFormatException(string message)
        : this(new KeyBindingError(message, 0, 0, string.Empty))
    {
    }

    /// <summary>Initializes a new instance of the <see cref="KeyBindingFormatException"/> class.</summary>
    /// <param name="message">The message.</param>
    /// <param name="innerException">The exception that caused this one.</param>
    public KeyBindingFormatException(string message, Exception innerException)
        : base(message, innerException)
    {
        Error = new(message, 0, 0, string.Empty);
    }

    /// <summary>Initializes a new instance of the <see cref="KeyBindingFormatException"/> class.</summary>
    /// <param name="error">The first problem found.</param>
    /// <exception cref="ArgumentNullException">The error is <see langword="null"/>.</exception>
    public KeyBindingFormatException(KeyBindingError error)
        : base(error?.ToString())
    {
        ArgumentNullException.ThrowIfNull(error);
        Error = error;
    }

    /// <summary>Gets the first problem found, with its line and action.</summary>
    public KeyBindingError Error { get; }
}
