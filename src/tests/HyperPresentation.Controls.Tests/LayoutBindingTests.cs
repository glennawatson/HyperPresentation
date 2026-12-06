// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Tests.Layouts;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks the class the generator writes from SettingsView.ui.json: the tree it builds and how it binds to a view model.</summary>
public sealed class LayoutBindingTests
{
    /// <summary>The level the user drags the slider to.</summary>
    private const double Dragged = 20;

    /// <summary>Verifies that the tree is built once, from the layout's values, with the hand-written hook called.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Content_IsBuiltOnceFromTheLayout()
    {
        using var view = new SettingsView();

        var first = view.Content;

        await Assert.That(view.Content).IsSameReferenceAs(first);
        await Assert.That(view.Builds).IsEqualTo(1);
        await Assert.That(first.Children.Count).IsEqualTo(1 + 1 + 1 + 1 + 1 + 1);
        await Assert.That(view.Save.IsDefault).IsTrue();
        await Assert.That(view.Scheme.SelectedText).IsEqualTo("Breeze Light");
        await Assert.That(view.Cancel.ToolTip).IsEqualTo("Close without saving");
        await Assert.That(view.DarkMode.ToolTip).IsEqualTo("Follows the desktop");
    }

    /// <summary>Verifies that observables reach the elements, inverted where asked, and plain members are read once.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Bind_FollowsObservables()
    {
        using var view = new SettingsView();
        using var model = new SettingsViewModel { Title = "Reading" };
        using var bindings = view.Bind(model);

        model.DarkMode.OnNext(true);
        model.CanSave.OnNext(false);
        model.Busy.OnNext(true);
        model.Title = "Changed later";

        await Assert.That(view.Title.Text).IsEqualTo("Reading");
        await Assert.That(view.DarkMode.IsChecked).IsTrue();
        await Assert.That(view.Save.IsEnabled).IsFalse();
        await Assert.That(view.Cancel.IsEnabled).IsFalse();
    }

    /// <summary>Verifies that the user's changes and signals reach the view model.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Bind_CarriesUserChangesBack()
    {
        using var view = new SettingsView();
        using var model = new SettingsViewModel();
        using var bindings = view.Bind(model);
        var dark = new List<bool>();
        var names = new List<string>();
        using var darkWatch = model.DarkMode.SubscribeSafe(dark.Add);
        using var nameWatch = model.NameEdits.SubscribeSafe(names.Add);

        view.DarkMode.Toggle();
        view.TextSize.Change(Dragged);
        view.UserName.Edit("Ada", 1 + 1 + 1);
        view.Save.Click();

        await Assert.That(dark).IsEquivalentTo([true]);
        await Assert.That(model.TextSize).IsEqualTo(Dragged);
        await Assert.That(names).IsEquivalentTo(["Ada"]);
        await Assert.That(model.Saves).IsEqualTo(1);
    }

    /// <summary>Verifies that disposing the bindings unlinks the view from the view model.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Bind_DisposedUnlinks()
    {
        using var view = new SettingsView();
        using var model = new SettingsViewModel();
        var bindings = view.Bind(model);

        bindings.Dispose();
        model.DarkMode.OnNext(true);
        view.Save.Click();

        await Assert.That(view.DarkMode.IsChecked).IsFalse();
        await Assert.That(model.Saves).IsEqualTo(0);
    }
}
