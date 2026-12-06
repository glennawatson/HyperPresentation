// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Text.Fonts;

/// <summary>Thrown when a font file's tables point outside the file or hold values no font can have.</summary>
public sealed class FontFormatException : Exception
{
    /// <summary>Initializes a new instance of the <see cref="FontFormatException"/> class.</summary>
    public FontFormatException()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="FontFormatException"/> class.</summary>
    /// <param name="message">What is wrong with the font.</param>
    public FontFormatException(string message)
        : base(message)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="FontFormatException"/> class.</summary>
    /// <param name="message">What is wrong with the font.</param>
    /// <param name="innerException">The failure that showed it.</param>
    public FontFormatException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
