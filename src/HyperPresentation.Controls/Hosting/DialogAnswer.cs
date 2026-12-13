// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Controls.Elements;

namespace HyperPresentation.Controls.Hosting;

/// <summary>One showing of a drawn dialog that answers once: by a button, by closing, or by being taken down when the subscription ends.</summary>
/// <param name="Dialog">The dialog shown.</param>
[DebuggerDisplay("DialogAnswer: {Dialog.Title}")]
public sealed record DialogAnswer(Dialog Dialog)
{
    /// <summary>One once the dialog has answered or been taken down.</summary>
    private int _answered;

    /// <summary>Claims the dialog's one answer and closes it.</summary>
    /// <returns><see langword="true"/> for the first answer; <see langword="false"/> once answered or taken down.</returns>
    public bool TryAnswer()
    {
        if (Interlocked.Exchange(ref _answered, 1) != 0)
        {
            return false;
        }

        Dialog.Close();
        return true;
    }

    /// <summary>Takes the dialog down when the subscription ends, answered or not, so no later answer is reported.</summary>
    public void TakeDown()
    {
        _ = Interlocked.Exchange(ref _answered, 1);
        Dialog.Close();
        Dialog.Dispose();
    }
}
