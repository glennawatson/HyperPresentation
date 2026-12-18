// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.Versioning;
using CsCheck;
using HyperPresentation.Platform.Windows.Accessibility;
using HyperPresentation.Platform.Windows.Accessibility.Uia;
using HyperPresentation.Platform.Windows.Shell;
using HyperPresentation.Platform.Windows.Win32;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Fuzz tests of the numbers copied from the Windows headers and of the window placement that full screen keeps.</summary>
public sealed class Win32ConstantsFuzzTests
{
    /// <summary>The header's <c>StructureChanged</c> event number.</summary>
    private const int StructureChangedEvent = 20_002;

    /// <summary>The header's <c>PropertyChanged</c> event number.</summary>
    private const int PropertyChangedEvent = 20_004;

    /// <summary>The header's <c>FocusChanged</c> event number.</summary>
    private const int FocusChangedEvent = 20_005;

    /// <summary>The header's <c>Invoked</c> event number.</summary>
    private const int InvokedEvent = 20_009;

    /// <summary>The header's <c>Selected</c> event number.</summary>
    private const int SelectedEvent = 20_012;

    /// <summary>The header's <c>SelectionChanged</c> event number.</summary>
    private const int SelectionChangedEvent = 20_014;

    /// <summary>The header's <c>TextChanged</c> event number.</summary>
    private const int TextChangedEvent = 20_015;

    /// <summary>The header's <c>Opened</c> event number.</summary>
    private const int OpenedEvent = 20_016;

    /// <summary>The header's <c>Closed</c> event number.</summary>
    private const int ClosedEvent = 20_017;

    /// <summary>The smallest side of a placed window, which every window frame fits in.</summary>
    private const int SmallestSide = 200;

    /// <summary>The largest side of a placed window.</summary>
    private const int LargestSide = 500;

    /// <summary>The furthest a window is placed from the corner of the screen.</summary>
    private const int Furthest = 100;

    /// <summary>The window style of an overlapped window that is not shown.</summary>
    private const long Overlapped = 0x00CF0000;

    /// <summary>Verifies the event numbers keep the values of <c>UIAutomationClient.h</c> and <c>UIAutomationCore.h</c>.</summary>
    [Test]
    public void Numbers_MatchTheHeaders() =>
        Gen.OneOf(
                new Number((int)UiaEventId.StructureChanged, StructureChangedEvent),
                new Number((int)UiaEventId.AutomationPropertyChanged, PropertyChangedEvent),
                new Number((int)UiaEventId.AutomationFocusChanged, FocusChangedEvent),
                new Number((int)UiaEventId.InvokeInvoked, InvokedEvent),
                new Number((int)UiaEventId.SelectionItemElementSelected, SelectedEvent),
                new Number((int)UiaEventId.TextTextSelectionChanged, SelectionChangedEvent),
                new Number((int)UiaEventId.TextTextChanged, TextChangedEvent),
                new Number((int)UiaEventId.WindowWindowOpened, OpenedEvent),
                new Number((int)UiaEventId.WindowWindowClosed, ClosedEvent),
                new Number((int)StructureChangeType.ChildAdded, 0),
                new Number((int)StructureChangeType.ChildRemoved, 1),
                new Number((int)StructureChangeType.ChildrenInvalidated, 1 + 1))
            .Sample(static number => number.Ours == number.Header, iter: FuzzCounts.Iterations);

    /// <summary>Verifies a list of no file types asks nothing of a dialog, and can be let go of any number of times.</summary>
    [Test]
    public void FileTypes_OfNoFilters_HoldNothing() =>
        LetGo();

    /// <summary>Verifies a window put back at a placement reports that placement when it next fills the screen.</summary>
    [Test]
    public void Placement_PutBack_IsReadAgain() =>
        PutBack();

    /// <summary>Makes and lets go of lists of no file types.</summary>
    [SupportedOSPlatform("windows")]
    private static void LetGo() =>
        Gen.Int[1, 1 + 1 + 1].Sample(
            static times =>
            {
                var types = FileTypes.Set(null!, []);
                for (var i = 0; i < times; i++)
                {
                    types.Dispose();
                }

                return types.ToString() is not null;
            },
            iter: FuzzCounts.Iterations);

    /// <summary>Puts a window at generated places.</summary>
    [SupportedOSPlatform("windows")]
    private static void PutBack()
    {
        using var window = new Win32Window(RenderBackendPreference.Cpu, new RecordingAccessibilityBridge());
        var handle = (nint)window.WindowHandle;
        Gen.Select(Gen.Int[0, Furthest], Gen.Int[0, Furthest], Gen.Int[SmallestSide, LargestSide], Gen.Int[SmallestSide, LargestSide], static (x, y, width, height) =>
            new Win32Placement(Overlapped, x, y, width, height))
            .Sample(
                placement =>
                {
                    Win32FullScreen.Leave(handle, placement);
                    var read = Win32FullScreen.Enter(handle);
                    Win32FullScreen.Leave(handle, read);
                    return read.X == placement.X && read.Y == placement.Y && read with { Style = placement.Style } == placement && window is { Accessibility: not IWin32AccessibilityBridge };
                },
                iter: FuzzCounts.CostlyIterations,
                threads: 1);
    }

    /// <summary>One copied number.</summary>
    /// <param name="Ours">The library's value.</param>
    /// <param name="Header">The header's value.</param>
    private sealed record Number(int Ours, int Header);
}
