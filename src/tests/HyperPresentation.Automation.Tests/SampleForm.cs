// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using ReactiveUI.Primitives;

namespace HyperPresentation.Automation.Tests;

/// <summary>A small form the tests drive: a named field, a check box, a slider, buttons and a list that scrolls. It belongs to the page's thread.</summary>
internal sealed class SampleForm : IDisposable
{
    /// <summary>The height of the scrolled list, which shows only its first rows.</summary>
    private const int ListHeight = 60;

    /// <summary>The number of rows in the scrolled list.</summary>
    private const int Rows = 12;

    /// <summary>The slider's highest value.</summary>
    private const int MostLevel = 10;

    /// <summary>The time a step waits in a test that expects it to run out of time.</summary>
    private const int ShortTimeoutMilliseconds = 400;

    /// <summary>Initializes a new instance of the <see cref="SampleForm"/> class.</summary>
    internal SampleForm()
    {
        _ = Save.Clicked.SubscribeSafe(_ => Saves++);
        _ = Far.Clicked.SubscribeSafe(_ => FarClicks++);
        Root.Add(new Label { Text = "Reader" });
        Root.Add(NameLabel);
        Root.Add(Name);
        Root.Add(Wrap);
        Root.Add(Level);
        Root.Add(Colour);
        Root.Add(Progress);
        Root.Add(Save);
        Root.Add(Delete);
        Root.Add(new Button { Text = "Copy" });
        Root.Add(new Button { Text = "Copy" });
        var rows = new Column();
        for (var i = 0; i < Rows; i++)
        {
            rows.Add(new Label { Text = $"Row {i}" });
        }

        rows.Add(Far);
        Panels.Add(List, rows);
        Root.Add(List);
    }

    /// <summary>Gets a timeout that gives up soon, for a step a test expects to run out of time.</summary>
    internal static TimeSpan Short => TimeSpan.FromMilliseconds(ShortTimeoutMilliseconds);

    /// <summary>Gets the form's top element.</summary>
    internal Column Root { get; } = new();

    /// <summary>Gets the label that names the field.</summary>
    internal Label NameLabel { get; } = new() { Text = "Name" };

    /// <summary>Gets the field.</summary>
    internal TextField Name { get; } = new() { Name = "name" };

    /// <summary>Gets the check box.</summary>
    internal CheckBox Wrap { get; } = new() { Text = "Wrap lines" };

    /// <summary>Gets the slider.</summary>
    internal Slider Level { get; } = new() { Maximum = MostLevel, AccessibleName = "Level" };

    /// <summary>Gets the drop-down list of colours.</summary>
    internal ComboBox Colour { get; } = new() { Items = ["Red", "Green", "Blue"], Name = "colour" };

    /// <summary>Gets a bar whose value a reader can read and not set.</summary>
    internal ProgressBar Progress { get; } = new() { AccessibleName = "Progress" };

    /// <summary>Gets the button that counts its clicks.</summary>
    internal Button Save { get; } = new() { Text = "Save", Name = "save" };

    /// <summary>Gets a button that cannot be used.</summary>
    internal Button Delete { get; } = new() { Text = "Delete", IsEnabled = false };

    /// <summary>Gets the list that scrolls.</summary>
    internal ScrollView List { get; } = new() { Height = ListHeight, Name = "list" };

    /// <summary>Gets the button below the part of the list that shows.</summary>
    internal Button Far { get; } = new() { Text = "Far" };

    /// <summary>Gets the number of times <see cref="Save"/> was clicked.</summary>
    internal int Saves { get; private set; }

    /// <summary>Gets the number of times <see cref="Far"/> was clicked.</summary>
    internal int FarClicks { get; private set; }

    /// <summary>Releases the form's elements, when no window has taken them.</summary>
    public void Dispose() => Root.Dispose();

    /// <summary>Opens a page on a new form.</summary>
    /// <param name="options">How the page opens.</param>
    /// <param name="cancellationToken">Cancels opening.</param>
    /// <returns>The page and its form.</returns>
    internal static async Task<(UiPage Page, SampleForm Form)> OpenAsync(UiPageOptions options, CancellationToken cancellationToken)
    {
        SampleForm? form = null;
        var page = await UiPage.LaunchAsync(() => (form = new()).Root, options, cancellationToken);
        return (page, form!);
    }
}
