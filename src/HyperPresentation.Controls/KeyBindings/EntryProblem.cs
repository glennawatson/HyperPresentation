// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.KeyBindings;

/// <summary>The first problem found in one entry while it is read, kept until the entry's action id is known.</summary>
/// <remarks>Internal: scratch state used only inside the file reader, which KeyBindingJson wraps.</remarks>
internal sealed class EntryProblem
{
    /// <summary>Gets the problem, or <see langword="null"/> when there is none.</summary>
    internal string? Message { get; private set; }

    /// <summary>Gets the line of the problem.</summary>
    internal int Line { get; private set; }

    /// <summary>Gets the column of the problem.</summary>
    internal int Column { get; private set; }

    /// <summary>Notes a problem; only the first is kept.</summary>
    /// <param name="message">The problem.</param>
    /// <param name="line">Its line.</param>
    /// <param name="column">Its column.</param>
    internal void Note(string message, int line, int column)
    {
        if (Message is not null)
        {
            return;
        }

        Message = message;
        Line = line;
        Column = column;
    }
}
