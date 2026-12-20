// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using CsCheck;
using HyperPresentation.Core.Input;
using HyperPresentation.Platform.Linux;
using HyperPresentation.Platform.Linux.Wayland;
using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Key repeat, touch, bringing a window forward and naming key symbols, which a Wayland program does for itself.</summary>
public sealed class WaylandDesktopInputTests
{
    /// <summary>The touchscreen object.</summary>
    private const string Touch = "wl_touch";

    /// <summary>The request that brings a window forward.</summary>
    private const string Activate = "xdg_activation_v1.activate";

    /// <summary>The longest key symbol name looked for.</summary>
    private const int LongestName = 64;

    /// <summary>More than the longest name.</summary>
    private const int LongerName = 80;

    /// <summary>The wl_keyboard.leave event.</summary>
    private const int KeyboardLeave = 2;

    /// <summary>The wl_keyboard.key event.</summary>
    private const int KeyboardKey = 3;

    /// <summary>The wl_keyboard.repeat_info event.</summary>
    private const int KeyboardRepeatInfo = 5;

    /// <summary>The evdev code of the A key.</summary>
    private const uint KeyA = 30;

    /// <summary>The evdev code of the B key.</summary>
    private const uint KeyB = 48;

    /// <summary>The evdev code of the left Shift key.</summary>
    private const uint ShiftKey = 42;

    /// <summary>A key pressed.</summary>
    private const uint Down = 1;

    /// <summary>A key let go.</summary>
    private const uint Up = 0;

    /// <summary>A fast repeat, in repeats a second.</summary>
    private const uint Rate = 1000;

    /// <summary>The presses a test waits for: the key itself and two repeats.</summary>
    private const int Presses = 3;

    /// <summary>A seat with a pointer, a keyboard and a touchscreen.</summary>
    private const uint AllDevices = 7;

    /// <summary>The serial the compositor gives an input.</summary>
    private const uint Serial = 1;

    /// <summary>The number of a second finger.</summary>
    private const uint SecondFinger = 1;

    /// <summary>The wl_touch events.</summary>
    private const int TouchDown = 0;

    /// <summary>The wl_touch.up event.</summary>
    private const int TouchUp = 1;

    /// <summary>The wl_touch.motion event.</summary>
    private const int TouchMotion = 2;

    /// <summary>The wl_touch.frame event.</summary>
    private const int TouchFrame = 3;

    /// <summary>The wl_touch.shape event, which the window leaves alone.</summary>
    private const int TouchShape = 5;

    /// <summary>The wl_touch.cancel event.</summary>
    private const int TouchCancel = 4;

    /// <summary>One in the compositor's fixed point numbers.</summary>
    private const uint FixedStep = 256;

    /// <summary>A place across the window.</summary>
    private const uint TouchX = 10;

    /// <summary>A place down the window.</summary>
    private const uint TouchY = 20;

    /// <summary>A repeating key is typed again and again until it is let go or the keyboard leaves.</summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task HeldKey_RepeatsUntilLetGo()
    {
        using var harness = WaylandWindowHarness.Start();
        var compositor = harness.Compositor;

        compositor.SendKeyboard(KeyboardRepeatInfo, Rate, 0);
        compositor.SendKeyboard(KeyboardKey, 0, 0, KeyA, Down);
        var repeated = harness.PumpUntil(() => Downs(harness) >= Presses);
        compositor.SendKeyboard(KeyboardKey, 0, 0, KeyB, Up);
        var before = Downs(harness);
        var other = harness.PumpUntil(() => Downs(harness) > before);
        compositor.SendKeyboard(KeyboardKey, 0, 0, KeyA, Up);
        _ = harness.Flush();
        var stopped = Downs(harness);
        _ = harness.Flush();
        var afterRelease = Downs(harness);
        compositor.SendKeyboard(KeyboardKey, 0, 0, KeyA, Down);
        compositor.SendKeyboard(KeyboardLeave, 0, 0);
        _ = harness.Flush();
        var left = Downs(harness);
        _ = harness.Flush();

        await Assert.That(repeated).IsTrue();
        await Assert.That(other).IsTrue();
        await Assert.That(afterRelease).IsEqualTo(stopped);
        await Assert.That(Downs(harness)).IsEqualTo(left);
        await Assert.That(harness.Events.Count(static found => found.Name == nameof(IPlatformWindow.TextInput))).IsGreaterThanOrEqualTo(Presses);
    }

    /// <summary>Modifiers never repeat, and nothing repeats when the compositor says so.</summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task ModifiersAndATurnedOffRepeat_DoNotRepeat()
    {
        var modifier = new WaylandKeyRepeat();
        modifier.Configure(int.MaxValue, -1);
        modifier.Press(ShiftKey, 0);
        var shift = modifier.TryTake(long.MaxValue, out _);
        modifier.Press(KeyA, 0);
        var letter = modifier.TryTake(1, out var code);
        var early = modifier.TryTake(1, out _);
        modifier.Configure(0, 0);
        var off = modifier.TryTake(long.MaxValue, out _);
        modifier.Press(KeyA, 0);

        await Assert.That(shift).IsFalse();
        await Assert.That(letter).IsTrue();
        await Assert.That(code).IsEqualTo(KeyA);
        await Assert.That(early).IsFalse();
        await Assert.That(off).IsFalse();
        await Assert.That(modifier.TryTake(long.MaxValue, out _)).IsFalse();
    }

    /// <summary>A wait never lasts past the next repeat, whatever the compositor's settings and the wait asked for.</summary>
    [Test]
    public void Limit_NeverWaitsPastTheNextRepeat() =>
        Gen.Select(Gen.Int, Gen.Int, Gen.Int, Gen.Long[0, int.MaxValue]).Sample(static (rate, delay, timeout, now) =>
        {
            var repeat = new WaylandKeyRepeat();
            repeat.Configure(rate, delay);
            repeat.Press(KeyA, now);
            var wait = repeat.Limit(timeout, now);
            return rate <= 0
                ? wait == timeout
                : wait >= 0 && (timeout < 0 || wait <= timeout) && wait <= Math.Max(0, delay) && repeat.TryTake(now + Math.Max(0, delay), out _);
        });

    /// <summary>The first finger is the pointer with its button down; a second finger is left alone.</summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task Touch_ActsAsThePointer()
    {
        using var harness = WaylandWindowHarness.Start();
        var compositor = harness.Compositor;
        compositor.SendCapabilities(AllDevices);
        _ = harness.Flush();
        _ = harness.Flush();

        compositor.SendEvent(Touch, TouchDown, Serial, 0, 0, 0, TouchX * FixedStep, TouchY * FixedStep);
        compositor.SendEvent(Touch, TouchDown, Serial, 0, 0, SecondFinger, 0, 0);
        compositor.SendEvent(Touch, TouchMotion, 0, SecondFinger, 0, 0);
        compositor.SendEvent(Touch, TouchMotion, 0, 0, (TouchX + 1) * FixedStep, TouchY * FixedStep);
        compositor.SendEvent(Touch, TouchFrame);
        compositor.SendEvent(Touch, TouchShape, 0, 0, 0);
        compositor.SendEvent(Touch, TouchUp, Serial, 0, SecondFinger);
        compositor.SendEvent(Touch, TouchUp, Serial, 0, 0);
        compositor.SendEvent(Touch, TouchMotion, 0, 0, 0, 0);
        compositor.SendEvent(Touch, TouchDown, Serial, 0, 0, 0, 0, 0);
        compositor.SendEvent(Touch, TouchCancel);
        compositor.SendEvent(Touch, TouchCancel);
        _ = harness.Flush();

        var pointers = harness.Events.Where(static found => found.Value is PointerInput).ToArray();
        await Assert.That(string.Join(',', pointers.Select(static found => string.Create(CultureInfo.InvariantCulture, $"{found.Name} {found.As<PointerInput>().X} {found.As<PointerInput>().Y}"))))
            .IsEqualTo("PointerMoved 10 20,PointerDown 10 20,PointerMoved 11 20,PointerUp 11 20,PointerMoved 0 0,PointerDown 0 0,PointerUp 0 0");
        await Assert.That(pointers[1].As<PointerInput>().Buttons).IsEqualTo(PointerButtons.Left);
    }

    /// <summary>A launcher's token brings the window forward as it opens, and Raise asks for one of its own.</summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task Raise_UsesAnActivationToken()
    {
        using var passed = new EnvironmentVariableScope(WaylandActivation.TokenVariable, "from-the-launcher");
        using var harness = WaylandWindowHarness.Start(new() { HasActivation = true });
        var compositor = harness.Compositor;

        harness.Window.Raise();
        harness.Window.Raise();
        var activated = harness.PumpUntil(() => compositor.Count(Activate) > 1);
        _ = harness.Flush();

        await Assert.That(activated).IsTrue();
        await Assert.That(compositor.Requests.First(static found => found.Name == Activate).Text).IsEqualTo("from-the-launcher");
        await Assert.That(compositor.Last(Activate)!.Text).IsEqualTo(FakeWaylandCompositor.GrantedToken);
        await Assert.That(compositor.Count("xdg_activation_token_v1.commit")).IsEqualTo(1);
        await Assert.That(compositor.Count("xdg_activation_token_v1.set_serial")).IsEqualTo(1);
        await Assert.That(Environment.GetEnvironmentVariable(WaylandActivation.TokenVariable)).IsNull();
    }

    /// <summary>A token another launch passed on brings the window forward as it is, and without one Raise asks for its own.</summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task Raise_WithATokenPassedOn_UsesIt()
    {
        using var passed = new EnvironmentVariableScope(WaylandActivation.TokenVariable, null);
        using var harness = WaylandWindowHarness.Start(new() { HasActivation = true });
        var compositor = harness.Compositor;

        harness.Window.Raise("from-a-second-launch");
        var activated = harness.PumpUntil(() => compositor.Count(Activate) > 0);
        var used = compositor.Last(Activate)!.Text;
        var asked = compositor.Count("xdg_activation_token_v1.commit");
        harness.Window.Raise(string.Empty);
        var again = harness.PumpUntil(() => compositor.Count(Activate) > 1);

        await Assert.That(activated).IsTrue();
        await Assert.That(used).IsEqualTo("from-a-second-launch");
        await Assert.That(asked).IsEqualTo(0);
        await Assert.That(again).IsTrue();
        await Assert.That(compositor.Last(Activate)!.Text).IsEqualTo(FakeWaylandCompositor.GrantedToken);
    }

    /// <summary>With no launcher token and no seat, Raise asks for a token that names only the window.</summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task Raise_WithoutASeat_NamesNoInput()
    {
        using var passed = new EnvironmentVariableScope(WaylandActivation.TokenVariable, null);
        using var harness = WaylandWindowHarness.Start(new() { HasActivation = true, HasSeat = false });

        harness.Window.Raise();
        var activated = harness.PumpUntil(() => harness.Compositor.Count(Activate) > 0);

        await Assert.That(activated).IsTrue();
        await Assert.That(harness.Compositor.Count("xdg_activation_token_v1.set_serial")).IsEqualTo(0);
    }

    /// <summary>A token with no text brings nothing forward.</summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task Raise_WithAnEmptyToken_ActivatesNothing()
    {
        using var passed = new EnvironmentVariableScope(WaylandActivation.TokenVariable, null);
        using var harness = WaylandWindowHarness.Start(new() { HasActivation = true, EmptyActivationToken = true });

        harness.Window.Raise();
        var destroyed = harness.PumpUntil(() => harness.Compositor.Count("xdg_activation_token_v1.destroy") > 0);

        await Assert.That(destroyed).IsTrue();
        await Assert.That(harness.Compositor.Count(Activate)).IsEqualTo(0);
    }

    /// <summary>A compositor without activation leaves raising to the user.</summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task Raise_WithoutActivation_SendsNothing()
    {
        using var harness = WaylandWindowHarness.Start();

        harness.Window.Raise();
        harness.Window.Raise("a-token");
        _ = harness.Flush();

        await Assert.That(harness.Compositor.Count("xdg_activation_v1.get_activation_token")).IsEqualTo(0);
        await Assert.That(harness.Compositor.Count(Activate)).IsEqualTo(0);
    }

    /// <summary>Names a key map uses give their symbols and characters, with no X11 library.</summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task KeysymTables_NameSymbolsAndCharacters()
    {
        await Assert.That(KeysymTables.Find("adiaeresis"u8)).IsEqualTo(0xE4U);
        await Assert.That(KeysymTables.Find("Cyrillic_a"u8)).IsEqualTo(0x6C1U);
        await Assert.That(KeysymTables.Find("U20AC"u8)).IsEqualTo(0x010020ACU);
        await Assert.That(KeysymTables.Find("U41"u8)).IsEqualTo(0x41U);
        await Assert.That(KeysymTables.Find("U110000"u8)).IsEqualTo(0U);
        await Assert.That(KeysymTables.Find("Ux"u8)).IsEqualTo(0U);
        await Assert.That(KeysymTables.Find("U41x"u8)).IsEqualTo(0U);
        await Assert.That(KeysymTables.Find(default)).IsEqualTo(0U);
        await Assert.That(KeysymTables.Character(0x6C1U)).IsEqualTo(0x430U);
        await Assert.That(KeysymTables.Character(0x590U)).IsEqualTo(0x6F0U);
        await Assert.That(KeysymTables.Character(0U)).IsEqualTo(0U);
    }

    /// <summary>Any bytes at all name a symbol or nothing.</summary>
    [Test]
    public void KeysymTables_TakeAnyName() =>
        Gen.Byte.Array[0, LongerName].Sample(static name => KeysymTables.Find(name) is var symbol && (name.Length is > 0 and <= LongestName || symbol == 0));

    /// <summary>Counts the key presses.</summary>
    /// <param name="harness">The window.</param>
    /// <returns>The count.</returns>
    private static int Downs(WaylandWindowHarness harness) => harness.Events.Count(static found => found.Name == nameof(IPlatformWindow.KeyDown));
}
