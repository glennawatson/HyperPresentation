// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.Versioning;
using CsCheck;
using HyperPresentation.Platform.Windows.Accessibility;
using HyperPresentation.Platform.Windows.Accessibility.Uia;
using HyperPresentation.Platform.Windows.Win32;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Windowing.Tests.Accessibility;

/// <summary>
/// Attaches the accessibility server, bridge and window hooks to real windows in generated orders, asks the windows for their
/// elements and closes them. Skips off Windows.
/// </summary>
[NotInParallel]
[SupportedOSPlatform("windows")]
public sealed class WindowsAccessibilityFuzzTests
{
    /// <summary>Why the test skips off Windows.</summary>
    private const string WindowsOnly = "UI Automation only runs on Windows.";

    /// <summary>The windows of each sample, the last of which is not a window.</summary>
    private const int Windows = 3;

    /// <summary>The sequences tried.</summary>
    private const int Runs = 150;

    /// <summary>The most steps of a sequence.</summary>
    private const int MostSteps = 24;

    /// <summary>What a step does.</summary>
    private enum Call
    {
        /// <summary>Starts a server.</summary>
        Start = 0,

        /// <summary>Attaches a window to the server.</summary>
        Attach = 1,

        /// <summary>Asks a window for its elements.</summary>
        Ask = 2,

        /// <summary>Asks a window for another object.</summary>
        AskOther = 3,

        /// <summary>Disposes the server.</summary>
        Stop = 4,

        /// <summary>Gives the bridge the tree.</summary>
        BridgeTree = 5,

        /// <summary>Gives the bridge a window.</summary>
        BridgeWindow = 6,

        /// <summary>Disposes the bridge.</summary>
        BridgeStop = 7,

        /// <summary>Hooks a window.</summary>
        Hook = 8,

        /// <summary>Disposes a hook.</summary>
        Unhook = 9,

        /// <summary>Closes a window.</summary>
        Close = 10,

        /// <summary>Makes the tree fail, or work again.</summary>
        Fail = 11,

        /// <summary>Asks whether assistive technology is listening.</summary>
        Listening = 12,
    }

    /// <summary>Any order of attaching, asking, stopping and closing is taken without failing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyOrderOfAttachingAndClosing_IsTaken()
    {
        if (!OperatingSystem.IsWindows())
        {
            Skip.Test(WindowsOnly);
            return;
        }

        var checkedCases = 0;
        Gen.Select(Gen.Enum<Call>(), Gen.Int[0, Windows - 1], static (call, window) => new Step(call, window)).Array[1, MostSteps].Sample(
            steps =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var scene = new Scene();
                foreach (var step in steps)
                {
                    if (!scene.Make(step))
                    {
                        return false;
                    }
                }

                return true;
            },
            iter: Runs,
            threads: 1);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(Runs);
    }

    /// <summary>Two windows, the tree they show and what serves it.</summary>
    private sealed class Scene : IDisposable
    {
        /// <summary>The message that asks a window for its elements.</summary>
        private const uint GetObjectMessage = 0x003D;

        /// <summary>The object number that asks for UI Automation elements.</summary>
        private const nint UiaRootObjectId = -25;

        /// <summary>A number no window has.</summary>
        private const long NoSuchWindow = 0xDEAD;

        /// <summary>The tree served.</summary>
        private readonly ScriptedUiaTree _tree = new();

        /// <summary>The windows.</summary>
        private readonly Win32Window[] _windows =
            [new(RenderBackendPreference.Cpu, new RecordingAccessibilityBridge()), new(RenderBackendPreference.Cpu, new RecordingAccessibilityBridge())];

        /// <summary>The providers hooks answer from.</summary>
        private readonly UiaElements _elements;

        /// <summary>The hooks made.</summary>
        private readonly List<UiaWindowHook> _hooks = [];

        /// <summary>The bridge.</summary>
        private readonly UiaAccessibilityBridge _bridge = new();

        /// <summary>The server, when one is running.</summary>
        private WindowsAccessibilityServer? _server;

        /// <summary>Initializes a new instance of the <see cref="Scene"/> class.</summary>
        public Scene()
        {
            _tree.Nodes[ScriptedUiaTree.WindowId] = _tree.Nodes[ScriptedUiaTree.WindowId] with { WindowNumber = _windows[0].WindowHandle };
            _elements = new(_tree);
        }

        /// <summary>Makes one step.</summary>
        /// <param name="step">The step.</param>
        /// <returns><see langword="true"/> when what came back was right.</returns>
        public bool Make(Step step)
        {
            var window = step.Window < _windows.Length ? _windows[step.Window].WindowHandle : NoSuchWindow;
            switch (step.Call)
            {
                case Call.Start:
                {
                    _server?.Dispose();
                    _server = WindowsAccessibilityServer.Start(_tree);
                    break;
                }

                case Call.Attach:
                {
                    _server?.AttachWindow(window);
                    break;
                }

                case Call.Ask:
                {
                    _ = NativeMethods.SendMessage((nint)window, GetObjectMessage, 0, UiaRootObjectId);
                    break;
                }

                case Call.AskOther:
                {
                    _ = NativeMethods.SendMessage((nint)window, GetObjectMessage, 0, step.Window);
                    break;
                }

                case Call.Stop:
                {
                    _server?.Dispose();
                    _server = null;
                    break;
                }

                default:
                {
                    return MakeOther(step, window);
                }
            }

            return true;
        }

        /// <inheritdoc/>
        public void Dispose()
        {
            _server?.Dispose();
            _bridge.Dispose();
            foreach (var hook in _hooks)
            {
                hook.Dispose();
            }

            foreach (var window in _windows)
            {
                window.Dispose();
            }

            _tree.Dispose();
        }

        /// <summary>Makes a step on the bridge, a hook, a window or the tree.</summary>
        /// <param name="step">The step.</param>
        /// <param name="window">The window's number.</param>
        /// <returns><see langword="true"/> when what came back was right.</returns>
        private bool MakeOther(Step step, long window)
        {
            switch (step.Call)
            {
                case Call.BridgeTree:
                {
                    _bridge.Attach(_tree);
                    break;
                }

                case Call.BridgeWindow:
                {
                    _bridge.AttachWindow(window);
                    break;
                }

                case Call.BridgeStop:
                {
                    _bridge.Dispose();
                    return !_bridge.TryAnswerGetObject(window, 0, UiaRootObjectId, out var answer) && answer == 0;
                }

                case Call.Hook:
                {
                    if (UiaWindowHook.Install(window, _elements, static _ => { }) is { } hook)
                    {
                        _hooks.Add(hook);
                    }

                    break;
                }

                case Call.Unhook:
                {
                    if (step.Window < _hooks.Count)
                    {
                        _hooks[step.Window].Dispose();
                    }

                    break;
                }

                case Call.Listening:
                {
                    var flag = WindowsAccessibilityServer.IsScreenReaderFlagSet();
                    var listening = _bridge.IsAssistiveTechnologyActive;
                    return listening == WindowsAccessibilityServer.IsAssistiveTechnologyListening() && (listening || !flag);
                }

                case Call.Close:
                {
                    if (step.Window < _windows.Length)
                    {
                        _windows[step.Window].Dispose();
                    }

                    break;
                }

                default:
                {
                    if (!_tree.FailingIds.Remove(ScriptedUiaTree.WindowId))
                    {
                        _ = _tree.FailingIds.Add(ScriptedUiaTree.WindowId);
                    }

                    break;
                }
            }

            return true;
        }
    }

    /// <summary>One thing done.</summary>
    /// <param name="Call">What is done.</param>
    /// <param name="Window">Which window it is done to.</param>
    private sealed record Step(Call Call, int Window);
}
