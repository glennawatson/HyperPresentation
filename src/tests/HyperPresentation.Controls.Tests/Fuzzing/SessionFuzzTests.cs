// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Hosting;
using HyperPresentation.Controls.Theming;
using HyperPresentation.Core.Accessibility;
using HyperPresentation.Core.Input;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>
/// Whole sessions with a window of several random elements: pointer, key and screen reader steps aimed at the parts the window
/// publishes, so that presses reach the rows, menus and pickers that open over it.
/// </summary>
public sealed class SessionFuzzTests
{
    /// <summary>The most elements in one window.</summary>
    private const int MostElements = 4;

    /// <summary>The most calls made to the elements before the session.</summary>
    private const int MostCalls = 24;

    /// <summary>The most steps in one session.</summary>
    private const int MostSteps = 60;

    /// <summary>The most sessions for one iteration of the shared count.</summary>
    private const int Sessions = 4;

    /// <summary>The kinds of canvas and of binding an app may have, besides none.</summary>
    private const int Offerings = 2;

    /// <summary>The range of the numbers picks and offsets are made from.</summary>
    private const int Choices = 10_000;

    /// <summary>The smallest window side.</summary>
    private const int SmallestSide = 20;

    /// <summary>The largest window side.</summary>
    private const int LargestSide = 900;

    /// <summary>The largest text size in points.</summary>
    private const int MostPoints = 30;

    /// <summary>The largest scroll in notches either way.</summary>
    private const int Notches = 4;

    /// <summary>The number of ways a step is taken, chosen between by its choice.</summary>
    private const int Ways = 4;

    /// <summary>One step in this many is taken the unusual way.</summary>
    private const int Unusual = 8;

    /// <summary>The parts of the window scale a step chooses between.</summary>
    private const int Scales = 9;

    /// <summary>The quarters in a whole scale.</summary>
    private const double Quarters = 4;

    /// <summary>The text size a window starts with.</summary>
    private const int UsualPoints = 10;

    /// <summary>Spreads the second coordinate of a point away from the first.</summary>
    private const int Spread = 7;

    /// <summary>The keys that move about, open and close.</summary>
    private static readonly Key[] Moving =
    [
        Key.Tab, Key.Enter, Key.Space, Key.Escape, Key.Up, Key.Down, Key.Left, Key.Right,
        Key.Home, Key.End, Key.PageUp, Key.PageDown, Key.Back, Key.Delete, Key.Menu, Key.F2,
    ];

    /// <summary>The kinds of step, as often as they are drawn.</summary>
    private static readonly Gen<Act> Acts = Gen.Frequency(
        (10, Gen.OneOf(Act.Click)),
        (3, Gen.OneOf(Act.Drag)),
        (2, Gen.OneOf(Act.Move)),
        (3, Gen.OneOf(Act.Scroll)),
        (12, Gen.OneOf(Act.Key)),
        (3, Gen.OneOf(Act.Text)),
        (4, Gen.OneOf(Act.Reader)),
        (2, Gen.OneOf(Act.Call)),
        (1, Gen.OneOf(Act.Restyle)),
        (1, Gen.OneOf(Act.Window)),
        (1, Gen.OneOf(Act.Dialog)),
        (1, Gen.OneOf(Act.Video)),
        (3, Gen.OneOf(Act.Host)));

    /// <summary>Mostly the moving keys, sometimes any key.</summary>
    private static readonly Gen<Key> Keys= Gen.Frequency((FuzzCounts.Common, Gen.OneOf(Moving)), (FuzzCounts.Rare, FuzzInputs.Key));

    /// <summary>Gets one step.</summary>
    private static Gen<SessionStep> Steps { get; } = Gen.Select(
        Acts,
        Gen.Int[0, Choices],
        Gen.Int[0, Choices],
        Keys,
        Gen.Frequency((FuzzCounts.Common, Gen.OneOf(KeyModifiers.None)), (FuzzCounts.Rare, FuzzInputs.Modifiers)),
        Gen.Int[0, Ways - 1],
        Gen.Int[0, Unusual - 1].Select(static value => value == 0),
        static (act, pick, other, key, held, way, odd) => new SessionStep(act, pick, other, key, held, way, odd));

    /// <summary>Gets what the window system offers.</summary>
    private static Gen<Offers> Offered { get; } = Gen.Select(
        Gen.Bool,
        Gen.Bool,
        Gen.OneOf(null, "pasted\ttext\r\nand more", string.Empty),
        Gen.Frequency((FuzzCounts.Common, Gen.Const(false)), (FuzzCounts.Rare, Gen.Const(true))),
        Gen.Int[0, Offerings],
        Gen.Frequency((FuzzCounts.Common, Gen.Const(0)), (FuzzCounts.Rare, Gen.Int[1, Offerings])),
        static (picker, chooser, clipboard, runs, canvas, bound) => new Offers(picker, chooser, clipboard, runs, canvas, bound));

    /// <summary>Gets the look of a window.</summary>
    private static Gen<UiWindowOptions> Looks { get; } = Gen.Select(
        Gen.Int[SmallestSide, LargestSide],
        Gen.Int[SmallestSide, LargestSide],
        Gen.Bool,
        Gen.Frequency((FuzzCounts.Common, Gen.OneOf(UsualPoints)), (FuzzCounts.Rare, Gen.Int[1, MostPoints])),
        Gen.Bool,
        Gen.Bool,
        static (width, height, dark, points, still, bars) => new UiWindowOptions("Session", width, height)
        {
            Palette = SoftPalettes.For(dark),
            TextPoints = points,
            ReduceMotion = still,
            ScrollBars = new(bars, null, null),
            ToolTipDelay = 0,
        });

    /// <summary>Gets one random session.</summary>
    private static Gen<Session> Cases { get; } = Gen.OneOf(ElementKindCatalogue.All)
        .SelectMany(static kind => kind.Calls.Array[0, MostCalls / MostElements].Select(calls => new Part(kind, calls)))
        .Array[1, MostElements]
        .SelectMany(static parts => Gen.Select(
            Looks,
            Steps.Array[0, MostSteps],
            Gen.OneOf(parts.Select(static part => part.Kind.Calls).ToArray()).Array[0, MostElements],
            Offered,
            MenuGen.Bar,
            MenuGen.Targets,
            static (look, steps, late, offers, bar, targets) => new Menued(look, steps, late, offers, bar, targets))
            .Select(chosen => new Session(parts, chosen.Look, chosen.Steps, chosen.Late, chosen.Offers, chosen.Bar, chosen.Targets)));

    /// <summary>Verifies that a window of any elements handles any session without failing.</summary>
    /// <param name="cancellationToken">The token.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyWindow_ThroughAnySession_DoesNotFail(CancellationToken cancellationToken)
    {
        var ran = 0;
        using var film = await MediaFiles.WriteVideoAsync([0, byte.MaxValue, 1], TimeSpan.FromMilliseconds(1), cancellationToken);
        await Cases.SampleAsync(
            async session =>
            {
                await Run(session, film.Path);
                ran++;
            },
            iter: FuzzCounts.Iterations * Sessions,
            threads: 1);

        await Assert.That(ran).IsGreaterThan(0);
    }

    /// <summary>Runs one session.</summary>
    /// <param name="session">The session.</param>
    /// <param name="film">The path of a video.</param>
    /// <returns>A task for the session.</returns>
    private static async Task Run(Session session, string film)
    {
        using var window = new FakeWindow(session.Look.Width, session.Look.Height)
        {
            HasBridge = true,
            HasSystemFilePicker = session.Offers.FilePicker,
            SystemColor = session.Offers.ColorChooser ? (uint)session.Steps.Length : null,
            ClipboardText = session.Offers.Clipboard,
        };
        var column = new Column();
        if (session.Bar.Length > 0)
        {
            column.Add(MenuGen.BuildBar(session.Bar));
            column.Add(MenuGen.BuildButton(session.Bar));
        }

        var elements = new IElement[session.Parts.Length];
        for (var index = 0; index < elements.Length; index++)
        {
            var element = session.Parts[index].Kind.Make();
            elements[index] = element;
            if (session.Targets.Length > 0 && (session.Targets[0].Choice & (1 << index)) != 0)
            {
                element.ContextMenu = MenuGen.BuildMenu(session.Targets);
            }

            foreach (var call in session.Parts[index].Calls)
            {
                Refusals.Allow(() => call.Run(element));
            }

            // A panel takes the element before it as a child; every other element sits in the column.
            if (index > 0 && elements[index - 1] is IPanel panel)
            {
                Refusals.Allow(() => panel.Add(element));
            }
            else
            {
                column.Add(element);
            }
        }

        using var screen = new ImageView();
        using var layers = new HostSteps();
        var stage = new SessionStage(window, elements, column, film, screen) { Layers = layers };
        column.Add(screen);
        SessionStage.AddCanvas(column, session.Offers.Canvas);
        using (var ui = stage.Open(session.Offers.Bound, session.Look))
        {
            ui.Draw();
            if (session.Offers.Runs)
            {
                Loop(stage, ui, session);
            }
            else
            {
                Pump(stage, ui, session);
            }
        }

        await stage.FinishAsync();
    }

    /// <summary>Takes the steps of a session one pump at a time.</summary>
    /// <param name="stage">The window.</param>
    /// <param name="ui">The running tree.</param>
    /// <param name="session">The session.</param>
    private static void Pump(SessionStage stage, UiWindow ui, Session session)
    {
        foreach (var step in session.Steps)
        {
            if (!ui.IsOpen)
            {
                return;
            }

            Take(stage, ui, session, step);
            ui.Pump(0);
            ui.Draw();
        }
    }

    /// <summary>Takes the steps of a session from inside the window's own loop.</summary>
    /// <param name="stage">The window.</param>
    /// <param name="ui">The running tree.</param>
    /// <param name="session">The session.</param>
    /// <exception cref="InvalidOperationException">The window did not close when asked, which would leave its loop running for ever.</exception>
    private static void Loop(SessionStage stage, UiWindow ui, Session session)
    {
        var next = 0;
        stage.Window.WhenPumped = () =>
        {
            if (next > session.Steps.Length)
            {
                throw new InvalidOperationException("The window did not close when asked.");
            }

            if (next == session.Steps.Length)
            {
                next++;
                stage.Window.Close();
                return;
            }

            Take(stage, ui, session, session.Steps[next]);
            next++;
        };
        ui.Run();
    }

    /// <summary>Takes one step of a session.</summary>
    /// <param name="stage">The window.</param>
    /// <param name="ui">The running tree.</param>
    /// <param name="session">The session.</param>
    /// <param name="step">The step.</param>
    private static void Take(SessionStage stage, UiWindow ui, Session session, SessionStep step)
    {
        var window = stage.Window;
        var at = Aim(window, session.Look, step.Pick, step.Other);
        var button = (uint)(step.Odd ? PointerButtons.Right : PointerButtons.Left);
        switch (step.Act)
        {
            case Act.Click:
            {
                Send(window, WindowEventKind.PointerDown, at, button, step.Held);
                Send(window, WindowEventKind.PointerUp, at, button, step.Held);
                break;
            }

            case Act.Drag:
            {
                var to = Aim(window, session.Look, step.Other, step.Pick);
                Send(window, WindowEventKind.PointerDown, at, button, step.Held);
                ui.Draw();
                Send(window, WindowEventKind.PointerMoved, to, button, step.Held);
                ui.Draw();
                Send(window, WindowEventKind.PointerUp, to, button, step.Held);
                break;
            }

            case Act.Move:
            {
                Send(window, step.Odd ? WindowEventKind.PointerLeft : WindowEventKind.PointerMoved, at, 0, step.Held);
                break;
            }

            case Act.Scroll:
            {
                Send(window, WindowEventKind.Scrolled, at, unchecked((uint)(((step.Other % (Notches + Notches + 1)) - Notches) * WindowEvent.ScrollNotch)), step.Held);
                break;
            }

            case Act.Key:
            {
                Send(window, WindowEventKind.KeyDown, at, (uint)step.Key, step.Held);
                Send(window, WindowEventKind.KeyUp, at, (uint)step.Key, step.Held);
                break;
            }

            case Act.Text:
            {
                Send(window, WindowEventKind.TextInput, at, (uint)(' ' + (step.Other % ('z' - ' '))), step.Held);
                break;
            }

            case Act.Reader:
            {
                Ask(window, step);
                break;
            }

            default:
            {
                Change(stage, ui, session, step);
                break;
            }
        }
    }

    /// <summary>Changes the window from the app's or the window system's side.</summary>
    /// <param name="stage">The window.</param>
    /// <param name="ui">The running tree.</param>
    /// <param name="session">The session.</param>
    /// <param name="step">The step.</param>
    private static void Change(SessionStage stage, UiWindow ui, Session session, SessionStep step)
    {
        switch (step.Act)
        {
            case Act.Call:
            {
                CallLate(session, stage.Elements, step.Pick);
                break;
            }

            case Act.Restyle:
            {
                ui.Restyle(session.Look with { Palette = SoftPalettes.For(step.Odd), TextPoints = 1 + (step.Other % MostPoints), ReduceMotion = step.Way > 1 });
                break;
            }

            case Act.Dialog:
            {
                DialogGen.Open(stage.Window, ui, step.Pick, step.Other, step.Odd);
                break;
            }

            case Act.Video:
            {
                stage.Video(ui, step.Way);
                break;
            }

            case Act.Host:
            {
                stage.Layers.Take(ui.Host, stage.Elements, step);
                break;
            }

            default:
            {
                Report(stage.Window, ui, step);
                break;
            }
        }
    }

    /// <summary>Makes one of the calls the app keeps for later on the element it was made for.</summary>
    /// <param name="session">The session.</param>
    /// <param name="elements">The elements.</param>
    /// <param name="pick">Chooses the call.</param>
    private static void CallLate(Session session, IElement[] elements, int pick)
    {
        if (session.Late.Length == 0)
        {
            return;
        }

        // A call made for another kind of element is refused by its cast.
        var call = session.Late[pick % session.Late.Length];
        var element = Array.Find(elements, element => call.Member.StartsWith($"{element.GetType().Name}.", StringComparison.Ordinal)) ?? elements[0];
        Refusals.Allow(() => call.Run(element));
    }

    /// <summary>Reports a change from the window system.</summary>
    /// <param name="window">The window.</param>
    /// <param name="ui">The running tree.</param>
    /// <param name="step">The step.</param>
    private static void Report(FakeWindow window, UiWindow ui, SessionStep step)
    {
        switch (step.Way)
        {
            case 0:
            {
                window.Scale = 1 + ((step.Other % Scales) / Quarters);
                Send(window, WindowEventKind.Resized, default, 0, step.Held);
                break;
            }

            case 1:
            {
                window.SwapBackend();
                Send(window, WindowEventKind.Exposed, default, 0, step.Held);
                break;
            }

            case 1 + 1:
            {
                ui.Context.Post(static _ => { }, null);
                break;
            }

            default:
            {
                Send(window, step.Odd ? WindowEventKind.CloseRequested : WindowEventKind.None, default, 0, step.Held);
                break;
            }
        }
    }

    /// <summary>Has a screen reader act on one of the published parts.</summary>
    /// <param name="window">The window.</param>
    /// <param name="step">The step.</param>
    private static void Ask(FakeWindow window, SessionStep step)
    {
        if (window.Tree is not { } tree || Parts(tree) is not { Count: > 0 } parts)
        {
            return;
        }

        var node = parts[step.Pick % parts.Count];
        _ = step.Way switch
        {
            0 => tree.DoAction(node.Id, 0),
            1 => tree.DoAction(node.Id, step.Other % Ways),
            _ when step.Odd => tree.SetCaret(node.Id, step.Other % Notches),
            _ => tree.Focus(node.Id),
        };
    }

    /// <summary>Chooses a point, mostly inside one of the published parts.</summary>
    /// <param name="window">The window.</param>
    /// <param name="look">The window's size.</param>
    /// <param name="pick">Chooses the part.</param>
    /// <param name="other">Chooses the place in it.</param>
    /// <returns>The point.</returns>
    private static Point Aim(FakeWindow window, UiWindowOptions look, int pick, int other)
    {
        if (window.Tree is { } tree && other % Unusual != 0 && Parts(tree) is { Count: > 0 } parts)
        {
            var bounds = parts[pick % parts.Count].Bounds;
            return new(bounds.X + (other % Math.Max(bounds.Width, 1)), bounds.Y + (other / Spread % Math.Max(bounds.Height, 1)));
        }

        return new((other % (look.Width + SmallestSide)) - (SmallestSide >> 1), (pick % (look.Height + SmallestSide)) - (SmallestSide >> 1));
    }

    /// <summary>Gets every published part.</summary>
    /// <param name="tree">The published tree.</param>
    /// <returns>The parts.</returns>
    private static List<AccessibleNode> Parts(IAccessibleTree tree)
    {
        var parts = new List<AccessibleNode>();
        var waiting = new Stack<int>();
        waiting.Push(tree.RootId);
        while (waiting.TryPop(out var id))
        {
            if (tree.Get(id) is not { } node)
            {
                continue;
            }

            parts.Add(node);
            foreach (var child in node.Children)
            {
                waiting.Push(child);
            }
        }

        return parts;
    }

    /// <summary>Sends one window event.</summary>
    /// <param name="window">The window.</param>
    /// <param name="kind">The kind.</param>
    /// <param name="at">The point.</param>
    /// <param name="code">The key, button or scroll.</param>
    /// <param name="held">The modifiers held.</param>
    private static void Send(FakeWindow window, WindowEventKind kind, Point at, uint code, KeyModifiers held) =>
        window.Raise(new(kind, at.X, at.Y, code, (uint)held));

    /// <summary>A point in the window.</summary>
    /// <param name="X">The x.</param>
    /// <param name="Y">The y.</param>
    private readonly record struct Point(int X, int Y);

    /// <summary>One element and the calls made to it before the session.</summary>
    /// <param name="Kind">The kind.</param>
    /// <param name="Calls">The calls.</param>
    private sealed record Part(ElementKind Kind, ElementCall[] Calls)
    {
        /// <inheritdoc/>
        public override string ToString() => $"{Kind.Name} [{string.Join("; ", Calls.Select(static call => call.ToString()))}]";
    }

    /// <summary>One session.</summary>
    /// <param name="Parts">The elements.</param>
    /// <param name="Look">The window's look.</param>
    /// <param name="Steps">The steps.</param>
    /// <param name="Late">The calls the app makes during the session.</param>
    /// <param name="Offers">What the window system offers.</param>
    /// <param name="Bar">The menus of a menu bar, if any.</param>
    /// <param name="Targets">The menus opened on the elements, if any.</param>
    private sealed record Session(Part[] Parts, UiWindowOptions Look, SessionStep[] Steps, ElementCall[] Late, Offers Offers, MenuSpec[] Bar, MenuSpec[] Targets)
    {
        /// <inheritdoc/>
        public override string ToString() =>
            $"{Offers} look {Look} parts [{string.Join(", ", Parts.Select(static part => part.ToString()))}] late [{string.Join("; ", Late.Select(static call => call.ToString()))}] "
            + $"steps [{string.Join(", ", Steps.Select(static step => step.ToString()))}]";
    }
}
