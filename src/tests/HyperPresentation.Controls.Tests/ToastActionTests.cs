// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Core.Input;
using HyperPresentation.Windowing.Windows;
using static HyperPresentation.Controls.Tests.HostInput;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks the toast with an action: its signal, the pointer, the keyboard, and how long it stays.</summary>
public sealed class ToastActionTests
{
    /// <summary>The words of a plain toast that replaces one with an action.</summary>
    private const string SavedText = "Saved";

    /// <summary>Seconds that are short of the least a toast with an action stays.</summary>
    private const int SecondsBeforeLimit = 7;

    /// <summary>Seconds that carry a clock past the least a toast with an action stays when added to <see cref="SecondsBeforeLimit"/>.</summary>
    private const int SecondsPastLimit = 2;

    /// <summary>The characters of words long enough to need the longest reading time.</summary>
    private const int LongWords = 150;

    /// <summary>The most seconds a toast stays.</summary>
    private const int LongestSeconds = 12;

    /// <summary>A time well past any toast's duration.</summary>
    private static readonly TimeSpan Long = TimeSpan.FromMinutes(1);

    /// <summary>Verifies pressing the action with the pointer signals once, completes the signal and takes the toast down.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Click_OnTheAction_SignalsAndDismisses()
    {
        using var rig = new ToastRig();
        rig.Show();

        _ = rig.Down(rig.ActionX, rig.ActionY);
        var held = rig.Host.Pressed == rig.Action;
        _ = rig.Up(rig.ActionX, rig.ActionY);

        await Assert.That(held).IsTrue();
        await Assert.That(rig.Presses).IsEqualTo(1);
        await Assert.That(rig.Completed).IsTrue();
        await Assert.That(rig.Host.Toast).IsNull();
    }

    /// <summary>Verifies a press that is let go away from the action does nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Release_AwayFromTheAction_DoesNotSignal()
    {
        using var rig = new ToastRig();
        rig.Show();

        _ = rig.Down(rig.ActionX, rig.ActionY);
        var used = rig.Up(rig.TextX, rig.TextY);

        await Assert.That(used).IsTrue();
        await Assert.That(rig.Presses).IsEqualTo(0);
        await Assert.That(rig.Host.Toast).IsNotNull();
        await Assert.That(rig.Host.Pressed).IsNull();
    }

    /// <summary>Verifies a release that no press on the action began is left to the window.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Release_WithoutAPressOnTheAction_IsNotUsed()
    {
        using var rig = new ToastRig();
        rig.Show();

        await Assert.That(rig.Up(rig.ActionX, rig.ActionY)).IsFalse();
        await Assert.That(rig.Presses).IsEqualTo(0);
    }

    /// <summary>Verifies a press on the toast away from its action is kept from the window under it and does not signal.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Press_OnTheToastText_IsUsedWithoutSignalling()
    {
        using var rig = new ToastRig();
        rig.Show();

        var used = rig.Down(rig.TextX, rig.TextY);

        await Assert.That(used).IsTrue();
        await Assert.That(rig.Host.Pressed).IsNull();
        await Assert.That(rig.Presses).IsEqualTo(0);
    }

    /// <summary>Verifies a press outside the toast goes to the window.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Press_OutsideTheToast_IsLeftToTheWindow()
    {
        using var rig = new ToastRig();
        rig.Show();

        _ = rig.Down(rig.OtherX, rig.OtherY);

        await Assert.That(rig.Host.Pressed).IsEqualTo(rig.Other);
    }

    /// <summary>Verifies a right press on the action is not a press of it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task RightPress_OnTheAction_IsNotAPress()
    {
        using var rig = new ToastRig();
        rig.Show();

        _ = PressWith(rig, PointerButtons.Right);

        await Assert.That(rig.Host.Pressed).IsNull();
        await Assert.That(rig.Presses).IsEqualTo(0);
    }

    /// <summary>Verifies the pointer over the action lights it, and over the rest of the toast lights nothing in the window.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Pointer_OverTheToast_LightsTheAction()
    {
        using var rig = new ToastRig();
        rig.Show();
        _ = rig.Move(rig.OtherX, rig.OtherY);

        var onAction = rig.Move(rig.ActionX, rig.ActionY);
        var litAction = rig.Host.Hovered == rig.Action;
        var onText = rig.Move(rig.TextX, rig.TextY);

        await Assert.That(onAction).IsTrue();
        await Assert.That(litAction).IsTrue();
        await Assert.That(onText).IsTrue();
        await Assert.That(rig.Host.Hovered).IsNull();
        await Assert.That(rig.Host.ToastHovered).IsTrue();
    }

    /// <summary>Verifies the pointer moving off the toast lets the window light what is under it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Pointer_MovingOff_LeavesTheToast()
    {
        using var rig = new ToastRig();
        rig.Show();
        _ = rig.Move(rig.ActionX, rig.ActionY);

        var used = rig.Move(rig.OtherX, rig.OtherY);

        await Assert.That(used).IsTrue();
        await Assert.That(rig.Host.ToastHovered).IsFalse();
        await Assert.That(rig.Host.Hovered).IsEqualTo(rig.Other);
    }

    /// <summary>Verifies moving about outside the toast changes nothing about it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Pointer_AwayFromTheToast_IsLeftToTheWindow()
    {
        using var rig = new ToastRig();
        rig.Show();

        _ = rig.Move(rig.OtherX, rig.OtherY);
        _ = rig.Move(1, 1);

        await Assert.That(rig.Host.ToastHovered).IsFalse();
    }

    /// <summary>Verifies the pointer leaving the window lets the toast run out.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task PointerLeft_ClearsTheHold()
    {
        using var rig = new ToastRig();
        rig.Show();
        _ = rig.Move(rig.ActionX, rig.ActionY);

        _ = rig.Leave();

        await Assert.That(rig.Host.ToastHovered).IsFalse();
    }

    /// <summary>Verifies a toast the pointer is over stays past its time, and runs its time again once the pointer goes.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Toast_UnderThePointer_StaysPastItsTime()
    {
        using var rig = new ToastRig();
        rig.Show();
        _ = rig.Move(rig.TextX, rig.TextY);

        rig.Clock.Advance(Long);
        var heldOpen = rig.Host.ExpireToast();
        _ = rig.Leave();
        var straightAfter = rig.Host.ExpireToast();
        rig.Clock.Advance(Long);
        var later = rig.Host.ExpireToast();

        await Assert.That(heldOpen).IsFalse();
        await Assert.That(straightAfter).IsFalse();
        await Assert.That(later).IsTrue();
        await Assert.That(rig.Host.Toast).IsNull();
        await Assert.That(rig.Completed).IsTrue();
        await Assert.That(rig.Presses).IsEqualTo(0);
    }

    /// <summary>Verifies a toast the keyboard is on stays past its time.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Toast_WithTheKeyboard_StaysPastItsTime()
    {
        using var rig = new ToastRig();
        rig.Show();
        _ = Press(rig.Host, Key.F6);

        rig.Clock.Advance(Long);
        var taken = rig.Host.ExpireToast();

        await Assert.That(taken).IsFalse();
        await Assert.That(rig.Host.Toast).IsNotNull();
    }

    /// <summary>Verifies a toast with an action stays at least eight seconds, however short its words.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Toast_WithAnAction_StaysAtLeastEightSeconds()
    {
        using var rig = new ToastRig();
        rig.Show();

        rig.Clock.Advance(TimeSpan.FromSeconds(SecondsBeforeLimit));
        var early = rig.Host.ExpireToast();
        rig.Clock.Advance(TimeSpan.FromSeconds(SecondsPastLimit));
        var late = rig.Host.ExpireToast();

        await Assert.That(early).IsFalse();
        await Assert.That(late).IsTrue();
    }

    /// <summary>Verifies a long text keeps the toast up for its reading time when that is more than eight seconds.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Toast_WithLongWords_StaysForReadingTime()
    {
        using var rig = new ToastRig();
        var words = new string('x', LongWords);

        _ = rig.Host.ShowToast(words, InfoKind.Information, "More");

        await Assert.That(rig.Host.Toast?.Duration).IsEqualTo(TimeSpan.FromSeconds(LongestSeconds));
    }

    /// <summary>Verifies F6 moves the keyboard to the action, and F6 again gives it back.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task F6_MovesTheKeyboardToTheActionAndBack()
    {
        using var rig = new ToastRig();
        rig.Show();
        rig.Host.Focus(rig.Other);

        var toToast = Press(rig.Host, Key.F6);
        var onAction = rig.Host.Focused == rig.Action;
        var visible = rig.Host.FocusVisible;
        var back = Press(rig.Host, Key.F6);

        await Assert.That(toToast).IsTrue();
        await Assert.That(onAction).IsTrue();
        await Assert.That(visible).IsTrue();
        await Assert.That(back).IsTrue();
        await Assert.That(rig.Host.Focused).IsEqualTo(rig.Other);
    }

    /// <summary>Verifies Tab leaves the toast for where the keyboard was.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Tab_OnTheAction_GivesTheKeyboardBack()
    {
        using var rig = new ToastRig();
        rig.Show();
        rig.Host.Focus(rig.Other);
        _ = Press(rig.Host, Key.F6);

        var used = Press(rig.Host, Key.Tab);

        await Assert.That(used).IsTrue();
        await Assert.That(rig.Host.Focused).IsEqualTo(rig.Other);
    }

    /// <summary>Verifies F6 with a modifier is not the toast's key.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task F6_WithAModifier_IsLeftToTheWindow()
    {
        using var rig = new ToastRig();
        rig.Show();

        _ = Press(rig.Host, Key.F6, KeyModifiers.Control);

        await Assert.That(rig.Host.Focused).IsNull();
    }

    /// <summary>Verifies Enter and Space press the action from the keyboard.</summary>
    /// <param name="key">The key.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(Key.Enter)]
    [Arguments(Key.Space)]
    public async Task Key_OnTheAction_PressesIt(Key key)
    {
        using var rig = new ToastRig();
        rig.Show();
        rig.Host.Focus(rig.Other);
        _ = Press(rig.Host, Key.F6);

        var used = Press(rig.Host, key);

        await Assert.That(used).IsTrue();
        await Assert.That(rig.Presses).IsEqualTo(1);
        await Assert.That(rig.Completed).IsTrue();
        await Assert.That(rig.Host.Toast).IsNull();
        await Assert.That(rig.Host.Focused).IsEqualTo(rig.Other);
    }

    /// <summary>Verifies Escape on the action takes the toast down without pressing it and gives the keyboard back.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Escape_OnTheAction_DismissesWithoutPressing()
    {
        using var rig = new ToastRig();
        rig.Show();
        rig.Host.Focus(rig.Other);
        _ = Press(rig.Host, Key.F6);

        var used = Press(rig.Host, Key.Escape);

        await Assert.That(used).IsTrue();
        await Assert.That(rig.Presses).IsEqualTo(0);
        await Assert.That(rig.Completed).IsTrue();
        await Assert.That(rig.Host.Toast).IsNull();
        await Assert.That(rig.Host.Focused).IsEqualTo(rig.Other);
    }

    /// <summary>Verifies another key on the action is left to the window.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task OtherKey_OnTheAction_IsLeftToTheWindow()
    {
        using var rig = new ToastRig();
        rig.Show();
        _ = Press(rig.Host, Key.F6);

        var used = Press(rig.Host, Key.A);

        await Assert.That(used).IsFalse();
        await Assert.That(rig.Host.Toast).IsNotNull();
    }

    /// <summary>Verifies a key that is not F6 is left alone while the keyboard is not on the action.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Enter_WithTheKeyboardElsewhere_DoesNotPressTheAction()
    {
        using var rig = new ToastRig();
        rig.Show();
        rig.Host.Focus(rig.Other);

        _ = Press(rig.Host, Key.Enter);

        await Assert.That(rig.Presses).IsEqualTo(0);
        await Assert.That(rig.Host.Toast).IsNotNull();
    }

    /// <summary>Verifies a new toast closes the old toast's signal and takes the keyboard back off its action.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task NewToast_ReplacesTheOldOne()
    {
        using var rig = new ToastRig();
        rig.Show();
        rig.Host.Focus(rig.Other);
        _ = Press(rig.Host, Key.F6);

        rig.Host.ShowToast(SavedText, InfoKind.Success);

        await Assert.That(rig.Completed).IsTrue();
        await Assert.That(rig.Host.Focused).IsEqualTo(rig.Other);
        await Assert.That(rig.Host.Toast?.Action).IsNull();
        await Assert.That(rig.Host.Toast?.Text).IsEqualTo(SavedText);
    }

    /// <summary>Verifies a toast with no action is not touched by the pointer or F6.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task PlainToast_IgnoresPointerAndF6()
    {
        using var rig = new ToastRig();
        rig.Host.ShowToast(SavedText, InfoKind.Success);
        rig.Draw();

        _ = rig.Move(1, 1);
        var key = Press(rig.Host, Key.F6);

        await Assert.That(key).IsFalse();
        await Assert.That(rig.Host.ToastHovered).IsFalse();
    }

    /// <summary>Verifies an open dialog owns the input, so the toast does not take the pointer or F6 and no longer holds the toast up.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Dialog_OwnsTheInputOverTheToast()
    {
        using var rig = new ToastRig();
        rig.Show();
        _ = rig.Move(rig.TextX, rig.TextY);
        var dialog = new Dialog { Title = "Sure?" };
        dialog.Add(new Button { Text = "OK" });

        rig.Host.ShowDialog(dialog);
        var key = Press(rig.Host, Key.F6);
        _ = rig.Down(rig.ActionX, rig.ActionY);

        await Assert.That(key).IsFalse();
        await Assert.That(rig.Host.ToastHovered).IsFalse();
        await Assert.That(rig.Host.Focused == rig.Action).IsFalse();
        await Assert.That(rig.Host.Pressed == rig.Action).IsFalse();
        await Assert.That(rig.Presses).IsEqualTo(0);
    }

    /// <summary>Verifies an open menu, popup or list owns the input, so the toast leaves F6 and the pointer alone.</summary>
    /// <param name="layer">What is open: 0 a menu, 1 a popup, 2 a list.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(0)]
    [Arguments(1)]
    [Arguments(2)]
    public async Task OpenLayer_OwnsTheInputOverTheToast(int layer)
    {
        using var rig = new ToastRig();
        rig.Show();
        _ = rig.Move(rig.TextX, rig.TextY);
        var menu = new Menu();
        menu.Add(new MenuItem { Text = "Item" });
        var popup = new Column();
        popup.Add(new TextField());
        using var list = new ComboBox();
        if (layer == 0)
        {
            rig.Host.ShowMenu(menu, 1, 1);
        }
        else if (layer == 1)
        {
            rig.Host.OpenPopup(popup);
        }
        else
        {
            rig.Host.OpenList = list;
        }

        _ = Press(rig.Host, Key.F6);

        await Assert.That(rig.Host.ToastHovered).IsFalse();
        await Assert.That(rig.Host.Focused == rig.Action).IsFalse();
    }

    /// <summary>Verifies only the left button's release and the pointer and key events are the toast's; other events are left to the window.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task OtherEvents_AreLeftToTheWindow()
    {
        using var rig = new ToastRig();
        rig.Show();

        var release = ElementInput.Handle(rig.Host, new(WindowEventKind.PointerUp, (int)rig.ActionX, (int)rig.ActionY, (uint)PointerButtons.Right, 0));
        var text = ElementInput.Handle(rig.Host, new(WindowEventKind.TextInput, 0, 0, 'a', 0));

        var keyUp = ElementInput.Handle(rig.Host, new(WindowEventKind.KeyUp, 0, 0, (uint)Key.F6, 0));
        var scroll = ElementInput.Handle(rig.Host, new(WindowEventKind.Scrolled, 0, 0, 0, 0));

        var exposed = ElementInput.Handle(rig.Host, new(WindowEventKind.Exposed, 0, 0, 0, 0));

        await Assert.That(release).IsFalse();
        await Assert.That(text).IsFalse();
        await Assert.That(keyUp).IsFalse();
        await Assert.That(scroll).IsFalse();
        await Assert.That(exposed).IsFalse();
        await Assert.That(rig.Host.Toast).IsNotNull();
    }

    /// <summary>Verifies only the shown toast's own button counts as its action.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task IsAction_IsTrueOnlyForTheShownToastsButton()
    {
        using var rig = new ToastRig();
        var before = ElementToasts.IsAction(rig.Host, rig.Other);
        rig.Show();

        await Assert.That(before).IsFalse();
        await Assert.That(ElementToasts.IsAction(rig.Host, rig.Other)).IsFalse();
        await Assert.That(ElementToasts.IsAction(rig.Host, rig.RequireAction())).IsTrue();
    }

    /// <summary>Verifies disposing the host takes the action's signal to its end.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Dispose_CompletesTheActionSignal()
    {
        var rig = new ToastRig();
        rig.Show();

        rig.Dispose();

        await Assert.That(rig.Completed).IsTrue();
    }

    /// <summary>Verifies a toast that runs out completes the action's signal without a press.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Expiry_CompletesTheActionSignal()
    {
        using var rig = new ToastRig();
        rig.Show();

        rig.Clock.Advance(Long);
        _ = rig.Host.ExpireToast();

        await Assert.That(rig.Completed).IsTrue();
        await Assert.That(rig.Presses).IsEqualTo(0);
    }

    /// <summary>Verifies a toast without words or without an action label is refused.</summary>
    /// <param name="text">The words.</param>
    /// <param name="action">The label.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("", "Undo")]
    [Arguments("Saved", "")]
    public async Task ShowToast_WithNothingToShow_IsRefused(string text, string action)
    {
        using var rig = new ToastRig();

        await Assert.That(() => rig.Host.ShowToast(text, InfoKind.Success, action)).Throws<ArgumentException>();
    }

    /// <summary>Verifies the action keeps its place and label in the toast's note.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Note_CarriesTheActionText()
    {
        using var rig = new ToastRig();
        rig.Show();

        await Assert.That(rig.Host.Toast?.ActionText).IsEqualTo(ToastRig.ActionText);
        await Assert.That(rig.Action?.Text).IsEqualTo(ToastRig.ActionText);
    }

    /// <summary>Presses a button other than the left at the action.</summary>
    /// <param name="rig">The rig.</param>
    /// <param name="button">The button.</param>
    /// <returns>Whether the press was used.</returns>
    private static bool PressWith(ToastRig rig, PointerButtons button) =>
        ElementInput.Handle(rig.Host, new(WindowEventKind.PointerDown, (int)rig.ActionX, (int)rig.ActionY, (uint)button, 0));
}
