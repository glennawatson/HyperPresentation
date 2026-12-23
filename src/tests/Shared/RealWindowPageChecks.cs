// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Automation;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Core.Accessibility;
using HyperPresentation.Windowing.Windows;
using ReactiveUI.Primitives;

namespace HyperPresentation.Testing;

/// <summary>The checks each system's test project runs on a page that drives one of its real windows.</summary>
internal static class RealWindowPageChecks
{
    /// <summary>The name typed into the field.</summary>
    private const string Typed = "Ada";

    /// <summary>The item chosen from the list.</summary>
    private const string Chosen = "Blue";

    /// <summary>Opens a real window with a small form, then fills, clicks, chooses, reads and takes a picture, as a test of an app does.</summary>
    /// <param name="open">Opens the system's window, drawn on the CPU so a picture can be taken.</param>
    /// <param name="cancellationToken">Cancels the checks.</param>
    /// <returns>A task representing the asynchronous checks.</returns>
    internal static async Task DriveAsync(Func<AccessibleWindow> open, CancellationToken cancellationToken)
    {
        var greets = 0;
        var colour = new ComboBox { Items = ["Red", "Green", Chosen], Name = "colour" };
        await using var page = await UiPage.LaunchOnDesktopAsync(
            open,
            () =>
            {
                var greeting = new Label { Name = "greeting" };
                var name = new TextField();
                var greet = new Button { Text = "Greet" };
                _ = greet.Clicked.SubscribeSafe(_ =>
                {
                    greets++;
                    greeting.Text = $"Welcome, {name.Text}";
                });
                var root = new Column();
                root.Add(new Label { Text = "Name" });
                root.Add(name);
                root.Add(greet);
                root.Add(greeting);
                root.Add(colour);
                return root;
            },
            new(),
            cancellationToken);

        await page.GetByLabel("Name").FillAsync(Typed, cancellationToken);
        await page.GetByRole(AccessibleRole.Button, "Greet").DoubleClickAsync(cancellationToken);
        await page.GetById("colour").SelectAsync(Chosen, cancellationToken);
        var greeted = await page.GetById("greeting").TextAsync(cancellationToken);
        var picture = await page.ScreenshotAsync(cancellationToken);
        var size = await page.InvokeAsync(static ui => ui.Platform.ClientSize, cancellationToken);

        await Assert.That(page.Headless).IsNull();
        await Assert.That(greeted).IsEqualTo($"Welcome, {Typed}");
        await Assert.That(greets).IsEqualTo(1 + 1);
        await Assert.That(await page.InvokeAsync(_ => colour.SelectedText, cancellationToken)).IsEqualTo(Chosen);
        await Assert.That(picture.Width).IsEqualTo(size.Width);
        await Assert.That(picture.Height).IsEqualTo(size.Height);
    }
}
