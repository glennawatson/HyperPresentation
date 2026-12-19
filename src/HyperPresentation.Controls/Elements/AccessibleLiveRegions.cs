// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Core.Accessibility;

namespace HyperPresentation.Controls.Elements;

/// <summary>
/// The words shown in status bars and information bars. A screen reader does not look at them unless it is told, so new words
/// there are announced, whether or not the reader has asked about the elements.
/// </summary>
[DebuggerDisplay("AccessibleLiveRegions: {_words.Count} elements")]
public sealed class AccessibleLiveRegions
{
    /// <summary>The words each element in a live region last showed.</summary>
    private readonly Dictionary<IElement, string> _words = [];

    /// <summary>The elements in a live region that have changed since the last frame.</summary>
    private readonly HashSet<IElement> _touched = [];

    /// <summary>Gets whether an element is a status bar or information bar, or is one the app asks to have announced, or lies in one.</summary>
    /// <param name="element">The element.</param>
    /// <returns><see langword="true"/> when new words there are announced.</returns>
    public static bool IsLive(IElement element)
    {
        ArgumentNullException.ThrowIfNull(element);
        for (var at = element; at is not null; at = at.Parent)
        {
            if (at.ElementState.Hints.AnnouncesChanges || ElementAccessibility.RoleOf(at) == AccessibleRole.StatusBar)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Remembers the words an element shows when it joins the window.</summary>
    /// <param name="element">The element.</param>
    public void Attach(IElement element)
    {
        if (!IsLive(element))
        {
            return;
        }

        _words[element] = WordsOf(element);
    }

    /// <summary>Marks an element to be looked at after this frame, when it is in a live region.</summary>
    /// <param name="element">The element.</param>
    public void Touch(IElement element)
    {
        if (!IsLive(element))
        {
            return;
        }

        _ = _touched.Add(element);
    }

    /// <summary>Forgets an element that has left the window.</summary>
    /// <param name="element">The element.</param>
    public void Forget(IElement element)
    {
        _ = _words.Remove(element);
        _ = _touched.Remove(element);
    }

    /// <summary>Forgets everything.</summary>
    public void Clear()
    {
        _words.Clear();
        _touched.Clear();
    }

    /// <summary>Announces the new words of the elements touched since the last call.</summary>
    /// <param name="tree">The tree to announce through.</param>
    public void Announce(ElementAccessibility tree)
    {
        ArgumentNullException.ThrowIfNull(tree);
        if (_touched.Count == 0)
        {
            return;
        }

        foreach (var element in _touched)
        {
            var words = WordsOf(element);
            var changed = !_words.TryGetValue(element, out var before) || !string.Equals(before, words, StringComparison.Ordinal);
            _words[element] = words;
            if (changed && words.Length > 0)
            {
                tree.Announce(words);
            }
        }

        _touched.Clear();
    }

    /// <summary>Gets the words an element shows now: nothing while it is hidden.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The words.</returns>
    private static string WordsOf(IElement element) => element switch
    {
        { IsVisible: false } => string.Empty,
        Label label => label.Text,
        InfoBar info => ElementKinds.NameOf(info)!,
        _ => string.Empty,
    };
}
