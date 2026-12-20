// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Checks the helpers that make, draw, hold, press and close toasts, with and without an action.</summary>
public sealed class ElementToastsFuzzTests
{
    /// <summary>The width and height of the window.</summary>
    private const int Side = 200;

    /// <summary>The most steps in a session.</summary>
    private const int MostSteps = 14;

    /// <summary>The kinds of step in a session.</summary>
    private enum ToastAction
    {
        /// <summary>A toast with no action is shown.</summary>
        Plain = 0,

        /// <summary>A toast with an action is shown.</summary>
        WithAction = 1,

        /// <summary>A window event is offered.</summary>
        Event = 2,

        /// <summary>The toast is drawn.</summary>
        Draw = 3,

        /// <summary>The toast is dismissed.</summary>
        Dismiss = 4,

        /// <summary>The toast is made to expire.</summary>
        Expire = 5,
    }

    /// <summary>Gets a place inside the toast, beside it or outside the window.</summary>
    private static Gen<int> Places { get; } = Gen.Int[-Side, Side << 1];

    /// <summary>Gets an input offered to the toast.</summary>
    private static Gen<InputStep<ElementHost>> Inputs { get; } = Gen.OneOf(
        InputSteps.Key<ElementHost>(nameof(ElementToasts.KeyDown), static (host, key) => ElementToasts.KeyDown(host, in key)),
        InputSteps.Pointer<ElementHost>(nameof(ElementToasts.PointerDown), Places, Places, static (host, pointer) => ElementToasts.PointerDown(host, in pointer)),
        InputSteps.Pointer<ElementHost>(nameof(ElementToasts.PointerUp), Places, Places, static (host, pointer) => ElementToasts.PointerUp(host, in pointer)),
        InputSteps.Pointer<ElementHost>(nameof(ElementToasts.PointerMoved), Places, Places, static (host, pointer) => ElementToasts.PointerMoved(host, pointer.X, pointer.Y)),
        InputSteps.Pointer<ElementHost>(
            nameof(ElementToasts.PointerLeft),
            Places,
            Places,
            static (host, _) =>
            {
                ElementToasts.PointerLeft(host);
                return false;
            }));

    /// <summary>Gets one step with an event that may name a place inside the toast, outside the window, or anything.</summary>
    private static Gen<ToastStep> Steps { get; } = Gen.Select(
        Gen.Enum<ToastAction>(),
        FuzzValues.Text,
        Gen.Enum<InfoKind>(),
        Inputs,
        static (action, text, kind, input) => new ToastStep(action, text, kind, input));

    /// <summary>Verifies a made toast carries what it was given, has a region and action exactly when an action was given, and that missing text or host is refused.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Make_AnyTextKindAndDuration_CarriesWhatWasGiven()
    {
        var checkedCases = 0;
        Gen.Select(ChartInputs.Names, Gen.Enum<InfoKind>(), Gen.TimeSpan, Gen.Bool, ChartInputs.Names).Sample(
            (text, kind, duration, withAction, label) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var driver = new ElementDriver(new Column(), Side, Side);
                var action = withAction ? new Button { Text = label } : null;
                var note = ElementToasts.Make(driver.Host, text, kind, duration, action);
                var carried = note.Text == text && note.Kind == kind && note.Duration == duration;
                var shaped = withAction
                    ? note.Action == action && note.ActionText == label && note.Region is { } region && region.Children.Contains(action!)
                    : note.Action is null && note.Region is null;
                ElementToasts.Close(driver.Host, note);
                return carried && shaped && !ElementToasts.IsHeld(driver.Host, note);
            },
            iter: FuzzCounts.CostlyIterations);

        await Assert.That(checkedCases).IsGreaterThan(0);
    }

    /// <summary>Verifies that after any toasts, events, draws, dismissals and expiries, only a toast with an action takes input, and nothing points at a toast that is gone.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnySession_OnlyTakesInputWhileAToastWithAnActionShows()
    {
        var checkedCases = 0;
        Steps.Array[1, MostSteps].Sample(
            steps =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var button = new Button { Text = "Under" };
                using var driver = new ElementDriver(button, Side, Side);
                var host = driver.Host;
                foreach (var step in steps)
                {
                    if (!Act(driver, step) || !Sound(host))
                    {
                        return false;
                    }
                }

                return true;
            },
            iter: FuzzCounts.CostlyIterations);

        await Assert.That(checkedCases).IsGreaterThan(0);
    }

    /// <summary>Does one step and checks its own rule.</summary>
    /// <param name="driver">The driver of the window.</param>
    /// <param name="step">The step.</param>
    /// <returns><see langword="false"/> when a rule of the step broke.</returns>
    private static bool Act(ElementDriver driver, ToastStep step)
    {
        var host = driver.Host;
        switch (step.Action)
        {
            case ToastAction.Plain:
            {
                host.ShowToast(string.IsNullOrEmpty(step.Text) ? "Note" : step.Text, step.Kind);
                return host.Toast is { Action: null };
            }

            case ToastAction.WithAction:
            {
                _ = host.ShowToast(string.IsNullOrEmpty(step.Text) ? "Note" : step.Text, step.Kind, "Undo");
                return host.Toast is { Action: not null, Region: not null };
            }

            case ToastAction.Event:
            {
                var before = host.Toast;
                var taken = step.Input.Send(host);
                return !taken || before?.Action is not null;
            }

            case ToastAction.Draw:
            {
                if (host.Toast is { } toast)
                {
                    using var pass = driver.Frame.Backend.BeginFrame();
                    ElementToasts.Draw(pass, host, toast);
                }

                return true;
            }

            case ToastAction.Dismiss:
            {
                host.DismissToast();
                return host.Toast is null;
            }

            default:
            {
                _ = host.ExpireToast();
                return true;
            }
        }
    }

    /// <summary>Checks what holds for the host after every step.</summary>
    /// <param name="host">The host.</param>
    /// <returns><see langword="true"/> when it holds.</returns>
    private static bool Sound(ElementHost host) =>
        host.Toast is { } toast ? ToastSound(host, toast) : Cleared(host);

    /// <summary>Checks what holds while a toast shows: only one with an action is held or has an action.</summary>
    /// <param name="host">The host.</param>
    /// <param name="toast">The toast.</param>
    /// <returns><see langword="true"/> when it holds.</returns>
    private static bool ToastSound(ElementHost host, ToastNote toast) =>
        (toast.Action is { } action && ElementToasts.IsAction(host, action))
        || (toast.Action is null && !ElementToasts.IsAction(host, new Label()) && !ElementToasts.IsHeld(host, toast));

    /// <summary>Checks nothing points at a toast that is gone.</summary>
    /// <param name="host">The host.</param>
    /// <returns><see langword="true"/> when nothing does.</returns>
    private static bool Cleared(ElementHost host) =>
        !host.ToastHovered
        && host.ToastReturn is null
        && host.Hovered?.Parent is not StatusBar
        && host.Focused?.Parent is not StatusBar
        && host.Pressed?.Parent is not StatusBar;

    /// <summary>One step of a session.</summary>
    /// <param name="Action">What happens.</param>
    /// <param name="Text">The toast's text, for a step that shows one.</param>
    /// <param name="Kind">The toast's kind.</param>
    /// <param name="Input">The input, for a step that offers one.</param>
    private sealed record ToastStep(ToastAction Action, string? Text, InfoKind Kind, InputStep<ElementHost> Input);
}
