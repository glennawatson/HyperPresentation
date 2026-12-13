// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.Controls.Tests.Layouts;

/// <summary>A translation for the sample layouts that marks each text, so a test can see which texts went through it.</summary>
public static class Translations
{
    /// <summary>Gets a text in brackets.</summary>
    /// <param name="text">The text as the layout writes it.</param>
    /// <returns>The marked text, once.</returns>
    public static IObservable<string> Mark(string text) => Signal.Return($"[{text}]");
}
