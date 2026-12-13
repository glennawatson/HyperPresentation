// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Disposables;

namespace HyperPresentation.Controls.Binding;

/// <summary>
/// Shows a layout's text in the app's language: each text goes through the app's translation, and the element takes every
/// translation it gives, so a change of language reaches a view that is already showing.
/// </summary>
public static class TranslatedTexts
{
    /// <summary>Follows the translations of one text.</summary>
    /// <param name="text">The text as the layout writes it.</param>
    /// <param name="translate">The app's translation, which gives the text in the current language and again each time it changes.</param>
    /// <param name="apply">Puts a translation on the element.</param>
    /// <param name="onError">Takes a failure of the translation.</param>
    /// <returns>What ends the following.</returns>
    public static IDisposable Follow(string text, Func<string, IObservable<string>> translate, Action<string> apply, Action<Exception> onError)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(translate);
        ArgumentNullException.ThrowIfNull(apply);
        ArgumentNullException.ThrowIfNull(onError);
        return translate(text).SubscribeSafe(apply, onError);
    }

    /// <summary>Follows the translations of a list of texts, such as a list's choices, and gives the whole list each time one changes.</summary>
    /// <param name="texts">The texts as the layout writes them.</param>
    /// <param name="translate">The app's translation.</param>
    /// <param name="apply">Puts the translated list on the element.</param>
    /// <param name="onError">Takes a failure of the translation.</param>
    /// <returns>What ends the following.</returns>
    public static IDisposable Follow(string[] texts, Func<string, IObservable<string>> translate, Action<string[]> apply, Action<Exception> onError)
    {
        ArgumentNullException.ThrowIfNull(texts);
        ArgumentNullException.ThrowIfNull(translate);
        ArgumentNullException.ThrowIfNull(apply);
        ArgumentNullException.ThrowIfNull(onError);
        var list = new TranslatedList(texts, apply);
        var subscriptions = new MultipleDisposable();
        for (var i = 0; i < texts.Length; i++)
        {
            var at = i;
            subscriptions.Add(translate(texts[i]).SubscribeSafe(translated => list.Take(at, translated), onError));
        }

        // The first translations arrive as each text is followed; the list is shown once, whole, after them.
        list.Start();
        return subscriptions;
    }
}
