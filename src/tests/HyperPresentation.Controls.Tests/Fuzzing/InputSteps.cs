// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Text;
using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Core.Input;
using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Makes random input for whatever takes it.</summary>
internal static class InputSteps
{
    /// <summary>The parts of a notch a scroll is measured in, as a touchpad gives parts of one.</summary>
    private const double NotchParts = 60;

    /// <summary>The most parts of a notch in one scroll, which is five notches.</summary>
    private const int MostParts = 300;

    /// <summary>The largest character typed, past the plain letters.</summary>
    private const int MostCharacter = 600;

    /// <summary>Gets the buttons of a pointer, or none.</summary>
    internal static Gen<PointerButtons> Buttons { get; } = Gen.OneOf(
        PointerButtons.Left,
        PointerButtons.Right,
        PointerButtons.Middle,
        PointerButtons.None);

    /// <summary>Gets scrolls of up to five notches each way, in parts of one.</summary>
    private static Gen<ScrollInput> Scrolls { get; } = Gen.Select<int, int, KeyModifiers, ScrollInput>(
        Gen.Int[-MostParts, MostParts],
        Gen.Int[-MostParts, MostParts],
        FuzzInputs.Modifiers,
        static (left, up, held) => new(left / NotchParts, up / NotchParts, held));

    /// <summary>Makes a key input.</summary>
    /// <typeparam name="T">What takes it.</typeparam>
    /// <param name="name">The method it goes to.</param>
    /// <param name="send">Gives it.</param>
    /// <returns>The steps.</returns>
    internal static Gen<InputStep<T>> Key<T>(string name, Func<T, KeyInput, bool> send) =>
        Gen.Select<Key, KeyModifiers, KeyInput>(FuzzInputs.Key, FuzzInputs.Modifiers, static (key, held) => new(key, held)).Select(key => Of(name, key, send));

    /// <summary>Makes a pointer input with any button or none.</summary>
    /// <typeparam name="T">What takes it.</typeparam>
    /// <param name="name">The method it goes to.</param>
    /// <param name="x">Where it is across.</param>
    /// <param name="y">Where it is down.</param>
    /// <param name="send">Gives it.</param>
    /// <returns>The steps.</returns>
    internal static Gen<InputStep<T>> Pointer<T>(string name, Gen<int> x, Gen<int> y, Func<T, PointerInput, bool> send) =>
        Gen.Select<int, int, PointerButtons, KeyModifiers, PointerInput>(x, y, Buttons, FuzzInputs.Modifiers, static (across, down, buttons, held) => new(across, down, buttons, held))
            .Select(pointer => Of(name, pointer, send));

    /// <summary>Makes a scroll.</summary>
    /// <typeparam name="T">What takes it.</typeparam>
    /// <param name="name">The method it goes to.</param>
    /// <param name="send">Gives it.</param>
    /// <returns>The steps.</returns>
    internal static Gen<InputStep<T>> Scroll<T>(string name, Func<T, ScrollInput, bool> send) => Scrolls.Select(scroll => Of(name, scroll, send));

    /// <summary>Makes a typed character, control characters included.</summary>
    /// <typeparam name="T">What takes it.</typeparam>
    /// <param name="name">The method it goes to.</param>
    /// <param name="send">Gives it.</param>
    /// <returns>The steps.</returns>
    internal static Gen<InputStep<T>> Text<T>(string name, Func<T, TypedCharacter, bool> send) =>
        Gen.Select<int, KeyModifiers, TypedCharacter>(Gen.Int[0, MostCharacter], FuzzInputs.Modifiers, static (character, held) => new(new Rune(character), held))
            .Select(typed => Of(name, typed, send));

    /// <summary>Makes every input a window gives its tree.</summary>
    /// <param name="x">Where the pointer is across.</param>
    /// <param name="y">Where the pointer is down.</param>
    /// <returns>The steps.</returns>
    internal static Gen<InputStep<ElementHost>> ToHost(Gen<int> x, Gen<int> y) => Gen.OneOf(
        Key<ElementHost>(nameof(ElementInput.KeyDown), static (host, key) => ElementInput.KeyDown(host, in key)),
        Key<ElementHost>(nameof(ElementInput.KeyUp), static (host, key) => ElementInput.KeyUp(host, in key)),
        Pointer<ElementHost>(nameof(ElementInput.PointerDown), x, y, static (host, pointer) => ElementInput.PointerDown(host, in pointer)),
        Pointer<ElementHost>(nameof(ElementInput.PointerUp), x, y, static (host, pointer) => ElementInput.PointerUp(host, in pointer)),
        Pointer<ElementHost>(nameof(ElementInput.PointerMoved), x, y, static (host, pointer) => ElementInput.PointerMoved(host, in pointer)),
        Pointer<ElementHost>(nameof(ElementInput.PointerCancelled), x, y, static (host, pointer) => ElementInput.PointerCancelled(host, in pointer)),
        Pointer<ElementHost>(nameof(ElementInput.PointerLeft), x, y, static (host, _) => ElementInput.PointerLeft(host)),
        Scroll<ElementHost>(nameof(ElementInput.Scrolled), static (host, scroll) => ElementInput.Scrolled(host, in scroll)),
        Text<ElementHost>(nameof(ElementInput.TextInput), static (host, typed) => ElementInput.TextInput(host, in typed)));

    /// <summary>Makes every pointer input a canvas gives its content.</summary>
    /// <param name="x">Where the pointer is across.</param>
    /// <param name="y">Where the pointer is down.</param>
    /// <returns>The steps.</returns>
    internal static Gen<InputStep<Canvas>> ToContent(Gen<int> x, Gen<int> y) => Gen.OneOf(
        Pointer<Canvas>(nameof(ICanvasContent.PointerDown), x, y, static (canvas, pointer) => canvas.Content!.PointerDown(in pointer, canvas.Bounds)),
        Pointer<Canvas>(nameof(ICanvasContent.PointerMoved), x, y, static (canvas, pointer) => canvas.Content!.PointerMoved(in pointer, canvas.Bounds)),
        Pointer<Canvas>(nameof(ICanvasContent.PointerUp), x, y, static (canvas, pointer) => canvas.Content!.PointerUp(in pointer, canvas.Bounds)));

    /// <summary>Makes a step of an input.</summary>
    /// <typeparam name="T">What takes it.</typeparam>
    /// <typeparam name="TInput">The type of input.</typeparam>
    /// <param name="name">The method it goes to.</param>
    /// <param name="input">The input.</param>
    /// <param name="send">Gives it.</param>
    /// <returns>The step.</returns>
    private static InputStep<T> Of<T, TInput>(string name, TInput input, Func<T, TInput, bool> send)
        where TInput : struct => new(name, $"{input}", target => send(target, input));
}
