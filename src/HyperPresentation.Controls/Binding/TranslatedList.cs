// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Binding;

/// <summary>The latest translation of each text of a list, and the element that shows them.</summary>
[DebuggerDisplay("TranslatedList: {_shown.Length} texts")]
internal sealed class TranslatedList
{
    /// <summary>The latest translation of each text, starting as written.</summary>
    private readonly string[] _shown;

    /// <summary>Puts the list on the element.</summary>
    private readonly Action<string[]> _apply;

    /// <summary>Whether the first translations are in, so each change is shown.</summary>
    private bool _started;

    /// <summary>Initializes a new instance of the <see cref="TranslatedList"/> class.</summary>
    /// <param name="texts">The texts as written.</param>
    /// <param name="apply">Puts the list on the element.</param>
    internal TranslatedList(string[] texts, Action<string[]> apply)
    {
        _shown = [.. texts];
        _apply = apply;
    }

    /// <summary>Takes a translation of one text, and shows the list when the first translations are in and it changed.</summary>
    /// <param name="index">The text's place in the list.</param>
    /// <param name="translated">The translation.</param>
    internal void Take(int index, string translated)
    {
        if (string.Equals(_shown[index], translated, StringComparison.Ordinal))
        {
            return;
        }

        _shown[index] = translated;
        if (_started)
        {
            _apply([.. _shown]);
        }
    }

    /// <summary>Shows the list with the first translations.</summary>
    internal void Start()
    {
        _started = true;
        _apply([.. _shown]);
    }
}
