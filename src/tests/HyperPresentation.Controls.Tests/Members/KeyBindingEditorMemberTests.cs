// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.KeyBindings;
using HyperPresentation.Controls.Tests.Fuzzing;
using HyperPresentation.Core.Input;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests.Members;

/// <summary>Checks a key binding editor builds its controls when given a registry, takes them down when the registry goes, and keeps them when it is given the same one again.</summary>
public sealed class KeyBindingEditorMemberTests
{
    /// <summary>The most registry changes in one fuzz case.</summary>
    private const int MostChanges = 8;

    /// <summary>The identifier of the example Save action.</summary>
    private const string SaveId = "file.save";

    /// <summary>The identifier of the example Open action.</summary>
    private const string OpenId = "file.open";

    /// <summary>The category of the example actions.</summary>
    private const string File = "File";

    /// <summary>Verifies that an editor with no registry shows nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task New_ShowsNothing()
    {
        using var editor = new KeyBindingEditor();

        using (Assert.Multiple())
        {
            await Assert.That(editor.Registry).IsNull();
            await Assert.That(editor.Children.Count).IsEqualTo(0);
        }
    }

    /// <summary>Verifies that giving a registry builds controls, and giving none takes them down.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Registry_BuildsControls_AndNullTakesThemDown()
    {
        using var editor = new KeyBindingEditor { Registry = Registry(SaveId, OpenId) };
        var built = editor.Children.Count;

        editor.Registry = null;

        using (Assert.Multiple())
        {
            await Assert.That(built).IsGreaterThan(0);
            await Assert.That(editor.Children.Count).IsEqualTo(0);
        }
    }

    /// <summary>Verifies that giving the same registry again leaves the controls as they are.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Registry_TheSameOneAgain_KeepsTheControls()
    {
        var registry = Registry(SaveId);
        using var editor = new KeyBindingEditor { Registry = registry };
        var first = editor.Children[0];

        editor.Registry = registry;

        await Assert.That(editor.Children[0]).IsSameReferenceAs(first);
    }

    /// <summary>Verifies that after any run of registries, with or without actions, or none, the editor has as many controls as a new editor given the last one.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyRegistries_LeaveTheControlsOfTheLastOne()
    {
        var cases = 0;
        Gen.Int[0, 2].Array[0, MostChanges].Sample(
            kinds =>
            {
                _ = Interlocked.Increment(ref cases);
                using var editor = new KeyBindingEditor();
                KeyBindingRegistry? last = null;
                foreach (var kind in kinds)
                {
                    last = kind == 0 ? null : Registry(kind == 1 ? [SaveId] : [SaveId, OpenId]);
                    editor.Registry = last;
                }

                using var fresh = new KeyBindingEditor { Registry = last };
                return editor.Children.Count == fresh.Children.Count;
            },
            iter: FuzzCounts.CostlyIterations);

        await Assert.That(cases).IsGreaterThan(0);
    }

    /// <summary>Verifies that keys and clicks leave the controls attached to the editor.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyInput_KeepsEveryControlInTheEditor() =>
        await Assert.That(ElementInWindow.KeepsRule(
            static () => new KeyBindingEditor { Registry = Registry([SaveId, OpenId]) },
            static editor => editor.Children.Count > 0 && editor.Children.All(child => ReferenceEquals(child.Parent, editor)))).IsTrue();

    /// <summary>Makes a registry with a Save and an Open action.</summary>
    /// <param name="ids">The identifiers of the actions to define.</param>
    /// <returns>The registry.</returns>
    private static KeyBindingRegistry Registry(params string[] ids)
    {
        var registry = new KeyBindingRegistry();
        foreach (var id in ids)
        {
            registry.Define(KeyAction.ForApp(id, id, File, "Does the action.", new KeyChord(id == SaveId ? Key.S : Key.O, KeyModifiers.Control)));
        }

        return registry;
    }
}
