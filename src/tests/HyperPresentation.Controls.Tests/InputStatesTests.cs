// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Core.Accessibility;
using HyperPresentation.Core.Input;
using HyperPresentation.Windowing.Windows;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks read-only and invalid fields, time pickers and suggestions.</summary>
public sealed class InputStatesTests
{
    /// <summary>The viewport's width.</summary>
    private const int Width = 640;

    /// <summary>The viewport's height.</summary>
    private const int Height = 400;

    /// <summary>The hour the time picker starts on.</summary>
    private const int Hour = 9;

    /// <summary>The minutes the time picker starts on.</summary>
    private const int Minutes = 30;

    /// <summary>The hour typed into the time picker.</summary>
    private const int TypedHour = 17;

    /// <summary>The minutes typed into the time picker.</summary>
    private const int TypedMinutes = 45;

    /// <summary>An afternoon hour on a 24 hour clock: two o'clock.</summary>
    private const int Afternoon = 14;

    /// <summary>The hour typed on a 12 hour clock: three.</summary>
    private const int AfternoonDigit = 3;

    /// <summary>The error the tests show.</summary>
    private const string LettersOnly = "Use letters only";

    /// <summary>A text the tests read.</summary>
    private const string Reference = "ref-2026";

    /// <summary>Verifies that a read-only field keeps its text against typing and cutting, but still copies.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ReadOnly_CopiesButKeepsItsText()
    {
        using var window = new FakeWindow(Width, Height);
        var field = new TextField { Text = Reference, IsReadOnly = true };
        using var ui = Open(window, field);
        ui.Host.Focus(field);

        Press(window, Key.A, KeyModifiers.Control);
        Press(window, Key.X, KeyModifiers.Control);
        Type(window, "x");
        Press(window, Key.Back, KeyModifiers.None);

        await Assert.That(field.Text).IsEqualTo(Reference);
        await Assert.That(window.ClipboardText).IsEqualTo(Reference);
    }

    /// <summary>Verifies that an error takes a band under the field and reads to screen readers as invalid with the message.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Error_ShowsUnderTheFieldAndReads()
    {
        using var window = new FakeWindow(Width, Height);
        var field = new TextField();
        using var ui = Open(window, field);
        var plain = field.Bounds.Height;
        field.Error = LettersOnly;
        Draw(window);
        using var readers = ElementAccessibility.Attach(ui.Host);
        var node = Find(readers, readers.RootId, AccessibleRole.Edit);

        await Assert.That(field.Bounds.Height).IsGreaterThan(plain);
        await Assert.That((node!.States & AccessibleStates.Invalid) != 0).IsTrue();
        await Assert.That(node.Description).IsEqualTo(LettersOnly);
    }

    /// <summary>Verifies that a time picker steps hours and minutes, moves between them, and takes typed digits.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TimePicker_StepsAndTakesDigits()
    {
        using var window = new FakeWindow(Width, Height);
        var picker = new TimePicker(CultureInfo.InvariantCulture) { Time = new(Hour, Minutes) };
        using var ui = Open(window, picker);
        var times = new List<TimeOnly>();
        using var watch = picker.TimeChanged.SubscribeSafe(times.Add);
        ui.Host.Focus(picker);

        Press(window, Key.Up, KeyModifiers.None);
        Press(window, Key.Right, KeyModifiers.None);
        Press(window, Key.Down, KeyModifiers.None);
        var stepped = picker.Time;
        Press(window, Key.Left, KeyModifiers.None);
        Type(window, "1745");

        await Assert.That(stepped).IsEqualTo(new TimeOnly(Hour + 1, Minutes - picker.MinuteStep));
        await Assert.That(picker.Time).IsEqualTo(new TimeOnly(TypedHour, TypedMinutes));
        await Assert.That(picker.Shown).IsEqualTo("17:45");
        await Assert.That(times.Count).IsGreaterThan(1 + 1);
    }

    /// <summary>Verifies that a 12 hour clock shows its mark and keeps typed hours in the same half of the day.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TimePicker_KeepsTheHalfOfTheDay()
    {
        var picker = new TimePicker(CultureInfo.GetCultureInfo("en-US")) { Time = new(Afternoon, 0) };

        picker.TypeDigit(TimeOnly.MinValue, AfternoonDigit);

        await Assert.That(picker.TwelveHours).IsTrue();
        await Assert.That(picker.Time).IsEqualTo(new TimeOnly(Afternoon + 1, 0));
        await Assert.That(picker.Shown).StartsWith("3:00 ");
    }

    /// <summary>Verifies that suggestions open as the user types, the keyboard stays in the field, and Enter takes the one lit.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Suggestions_OpenAndAreTaken()
    {
        using var window = new FakeWindow(Width, Height);
        var field = new TextField { Suggestions = ["Reading guide", "Release notes", "Shortcuts"] };
        using var ui = Open(window, field);
        ui.Host.Focus(field);

        Type(window, "re");
        Draw(window);
        var shown = field.SuggestionList.Items.Count;
        var popupOpen = ui.Host.Popup == field.SuggestionList;
        var keyboard = ui.Host.Focused;
        Press(window, Key.Down, KeyModifiers.None);
        Press(window, Key.Down, KeyModifiers.None);
        Press(window, Key.Enter, KeyModifiers.None);

        await Assert.That(shown).IsEqualTo(1 + 1);
        await Assert.That(popupOpen).IsTrue();
        await Assert.That(keyboard).IsEqualTo(field);
        await Assert.That(field.Text).IsEqualTo("Release notes");
        await Assert.That(ui.Host.Popup).IsNull();
    }

    /// <summary>Verifies that Escape closes the suggestions and leaves the text as typed.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Suggestions_EscapeCloses()
    {
        using var window = new FakeWindow(Width, Height);
        var field = new TextField { Suggestions = ["Reading guide"] };
        using var ui = Open(window, field);
        ui.Host.Focus(field);

        Type(window, "rea");
        Press(window, Key.Escape, KeyModifiers.None);

        await Assert.That(ui.Host.Popup).IsNull();
        await Assert.That(field.Text).IsEqualTo("rea");
    }

    /// <summary>Draws a read-only field, a field with an error and a time picker in the soft light scheme.</summary>
    /// <param name="cancellationToken">Cancels saving the picture.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Gallery_DrawsStates(CancellationToken cancellationToken)
    {
        using var frame = new CpuFrame(Width, Height);
        var column = new Column { Padding = Width >> 1 >> 1 >> 1 >> 1 >> 1 };
        column.Add(new TextField { Text = Reference, IsReadOnly = true });
        column.Add(new TextField { Text = "ab12", Error = LettersOnly });
        column.Add(new TimePicker(CultureInfo.GetCultureInfo("en-US")) { Time = new(Afternoon, Minutes) });
        using var host = await ElementsGallery.DrawAsync(frame, Theming.SoftPalettes.Light, "elements-input-states.png", column, cancellationToken);

        await Assert.That(column.Children[1].Bounds.Height).IsGreaterThan(column.Children[0].Bounds.Height);
    }

    /// <summary>Finds the first node of a role at or under a node.</summary>
    /// <param name="readers">The published tree.</param>
    /// <param name="id">Where to start.</param>
    /// <param name="role">The role.</param>
    /// <returns>The node, or <see langword="null"/>.</returns>
    private static AccessibleNode? Find(ElementAccessibility readers, int id, AccessibleRole role)
    {
        if (readers.Get(id) is not { } node)
        {
            return null;
        }

        if (node.Role == role)
        {
            return node;
        }

        foreach (var child in node.Children)
        {
            if (Find(readers, child, role) is { } found)
            {
                return found;
            }
        }

        return null;
    }

    /// <summary>Opens a window on one element in a column.</summary>
    /// <param name="window">The window.</param>
    /// <param name="element">The element.</param>
    /// <returns>The running window.</returns>
    private static Hosting.UiWindow Open(FakeWindow window, Element element)
    {
        var column = new Column();
        column.Add(element);
        var ui = Hosting.UiWindow.Attach(window, column, new("States", 0, 0));
        Draw(window);
        return ui;
    }

    /// <summary>Asks the window to draw.</summary>
    /// <param name="window">The window.</param>
    private static void Draw(FakeWindow window) => window.Raise(new(WindowEventKind.Exposed, 0, 0, 0, 0));

    /// <summary>Presses a key.</summary>
    /// <param name="window">The window.</param>
    /// <param name="key">The key.</param>
    /// <param name="held">The modifiers.</param>
    private static void Press(FakeWindow window, Key key, KeyModifiers held) =>
        window.Raise(new(WindowEventKind.KeyDown, 0, 0, (uint)key, (uint)held));

    /// <summary>Types text.</summary>
    /// <param name="window">The window.</param>
    /// <param name="text">The text.</param>
    private static void Type(FakeWindow window, string text)
    {
        foreach (var character in text)
        {
            window.Raise(new(WindowEventKind.TextInput, 0, 0, character, 0));
        }
    }
}
