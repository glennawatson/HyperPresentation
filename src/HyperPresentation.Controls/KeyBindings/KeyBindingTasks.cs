// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.KeyBindings;

/// <summary>Gives answers that need no waiting.</summary>
internal static class KeyBindingTasks
{
    /// <summary>Applies a file to a draft.</summary>
    /// <param name="draft">The draft.</param>
    /// <param name="file">The file.</param>
    /// <param name="defaults">Whether the file is a host's defaults rather than a person's overrides.</param>
    /// <returns><see langword="true"/>, as loading always counts as a change.</returns>
    internal static bool Done(KeyBindingDraft draft, KeyBindingFile file, bool defaults)
    {
        if (defaults)
        {
            draft.ApplyDefaults(file);
        }
        else
        {
            draft.ApplyOverrides(file);
        }

        return true;
    }
}
