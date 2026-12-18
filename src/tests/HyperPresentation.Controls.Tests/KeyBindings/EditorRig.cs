// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.KeyBindings;
using static HyperPresentation.Controls.Tests.KeyBindings.KeyBindingTestKit;

namespace HyperPresentation.Controls.Tests.KeyBindings;

/// <summary>A window holding a key binding editor of a registry with three host actions, and helpers that find the editor's parts.</summary>
internal sealed class EditorRig : IDisposable
{
    /// <summary>The index of the status label among the editor's top level labels.</summary>
    private const int StatusPosition = 1;

    /// <summary>Initializes a new instance of the <see cref="EditorRig"/> class.</summary>
    internal EditorRig()
        : this(Width, Height)
    {
        Driver.Paint();
    }

    /// <summary>Initializes a new instance of the <see cref="EditorRig"/> class with a window of a size.</summary>
    /// <param name="width">The window's width.</param>
    /// <param name="height">The window's height.</param>
    internal EditorRig(int width, int height)
    {
        Editor = new();
        Driver = new(Editor, width, height);
        Driver.Host.Conventions = Driver.Host.Conventions with { SymbolShortcuts = false };
        Registry = new();
        Registry.Define(
        [
            KeyAction.ForApp(SaveId, "Save", "File", "Saves the document.", Chord("Ctrl+S")),
            KeyAction.ForApp(OpenId, "Open", "File", Chord("Ctrl+O")),
            KeyAction.ForApp("view.zoom", "Zoom in", "View", "Makes it larger.", Chord("Ctrl+Shift+Z")),
        ]);
        Editor.Registry = Registry;
    }

    /// <summary>Gets the editor.</summary>
    internal KeyBindingEditor Editor { get; }

    /// <summary>Gets the driver.</summary>
    internal ElementDriver Driver { get; }

    /// <summary>Gets the registry.</summary>
    internal KeyBindingRegistry Registry { get; }

    /// <inheritdoc/>
    public void Dispose()
    {
        Driver.Dispose();
        Registry.Dispose();
    }

    /// <summary>Finds every element of a type in a tree.</summary>
    /// <typeparam name="T">The element type.</typeparam>
    /// <param name="root">The root.</param>
    /// <returns>The elements, in tree order.</returns>
    internal static List<T> Collect<T>(IElement root)
        where T : class, IElement
    {
        List<T> found = [];
        Walk(root, found);
        return found;
    }

    /// <summary>Finds the first element of a type that passes a test.</summary>
    /// <typeparam name="T">The element type.</typeparam>
    /// <param name="root">The root.</param>
    /// <param name="test">The test.</param>
    /// <returns>The element, or <see langword="null"/>.</returns>
    internal static T? Find<T>(IElement root, Predicate<T> test)
        where T : class, IElement => Collect<T>(root).Find(test);

    /// <summary>Gets the text of every label in a tree.</summary>
    /// <param name="root">The root.</param>
    /// <returns>The texts.</returns>
    internal static List<string> Texts(IElement root)
    {
        var texts = Collect<Label>(root).ConvertAll(static l => l.Text);
        texts.AddRange(Collect<RichLabel>(root).ConvertAll(static l => l.PlainText));
        return texts;
    }

    /// <summary>Finds the first wrapping sentence of a tree that passes a test.</summary>
    /// <param name="root">The root.</param>
    /// <param name="test">The test on the sentence's plain text.</param>
    /// <returns>The label, or <see langword="null"/>.</returns>
    internal static RichLabel? FindSentence(IElement root, Predicate<string> test) => Collect<RichLabel>(root).Find(label => test(label.PlainText));

    /// <summary>Gets what the status line says.</summary>
    /// <returns>The sentence.</returns>
    internal string Status() => Editor.Children.OfType<RichLabel>().ElementAt(StatusPosition).PlainText;

    /// <summary>Adds the elements of a type under an element to a list.</summary>
    /// <typeparam name="T">The element type.</typeparam>
    /// <param name="element">The element.</param>
    /// <param name="found">The list.</param>
    private static void Walk<T>(IElement element, List<T> found)
        where T : class, IElement
    {
        if (element is T match)
        {
            found.Add(match);
        }

        if (element is not IPanel panel)
        {
            return;
        }

        foreach (var child in panel.Children)
        {
            Walk(child, found);
        }
    }
}
