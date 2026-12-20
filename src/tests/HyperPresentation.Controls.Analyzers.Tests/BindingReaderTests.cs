// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Generator;

namespace HyperPresentation.Controls.Analyzers.Tests;

/// <summary>Checks how a binding reaches the view model and the element, in each direction, and each way it can be refused.</summary>
public sealed class BindingReaderTests
{
    /// <summary>Verifies that a binding that fits is written, with the code that carries it and no report.</summary>
    /// <param name="root">The element.</param>
    /// <param name="code">What the generated code holds.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("""{ "type": "CheckBox", "isChecked": { "bind": "Flag", "mode": "twoWay" } }""", "viewModel.Flag.OnNext(value)")]
    [Arguments("""{ "type": "CheckBox", "isChecked": { "bind": "Flag", "mode": "twoWay", "invert": true } }""", "viewModel.Flag.OnNext(!value)")]
    [Arguments("""{ "type": "CheckBox", "isChecked": { "bind": "Off", "mode": "twoWay" } }""", "viewModel.Off = value")]
    [Arguments("""{ "type": "CheckBox", "isChecked": { "bind": "On", "mode": "twoWay", "invert": true } }""", "viewModel.On = !value")]
    [Arguments("""{ "type": "Slider", "value": { "bind": "Size", "mode": "twoWay" } }""", "viewModel.Size = value")]
    [Arguments("""{ "type": "Slider", "value": { "bind": "Doubles", "mode": "twoWay" } }""", "viewModel.Doubles.OnNext(value)")]
    [Arguments("""{ "type": "TextField", "text": { "bind": "Field", "mode": "twoWay" } }""", "viewModel.Field = value")]
    [Arguments("""{ "type": "Label", "text": { "bind": "Typed" } }""", "viewModel.Typed.SubscribeSafe")]
    [Arguments("""{ "type": "Label", "text": { "bind": "FromBase", "mode": "oneTime" } }""", "_element0!.Text = viewModel.FromBase;")]
    [Arguments("""{ "type": "Label", "text": { "bind": "Typed", "mode": "oneWay" } }""", "viewModel.Typed.SubscribeSafe")]
    [Arguments("""{ "type": "Label", "text": { "bind": "FromFace", "mode": "oneTime" } }""", "((global::Sample.IFace)viewModel).FromFace")]
    [Arguments("""{ "type": "Slider", "value": { "bind": "Count", "mode": "twoWay" } }""", "viewModel.Count = global::System.Convert.ToInt32(value)")]
    [Arguments("""{ "type": "Slider", "value": { "bind": "Ints", "mode": "twoWay" } }""", "viewModel.Ints.OnNext(global::System.Convert.ToInt32(value))")]
    [Arguments("""{ "type": "NumberBox", "value": { "bind": "Price", "mode": "twoWay" } }""", "viewModel.Price = global::System.Convert.ToDecimal(value)")]
    [Arguments("""{ "type": "NumberBox", "value": { "bind": "Price", "mode": "oneTime" } }""", "_element0!.Value = global::System.Convert.ToDouble(viewModel.Price);")]
    [Arguments("""{ "type": "NumberBox", "value": { "bind": "Count", "mode": "oneTime" } }""", "_element0!.Value = viewModel.Count;")]
    [Arguments("""{ "type": "ComboBox", "selectedIndex": { "bind": "Sheet", "mode": "twoWay" } }""", "viewModel.Sheet = (global::Sample.Paper)global::System.Convert.ToByte(value)")]
    [Arguments("""{ "type": "ComboBox", "selectedIndex": { "bind": "Sheet", "mode": "oneTime" } }""", "_element0!.SelectedIndex = global::System.Convert.ToInt32((byte)(viewModel.Sheet));")]
    [Arguments("""{ "type": "ComboBox", "selectedIndex": { "bind": "Sheets", "mode": "twoWay" } }""", "viewModel.Sheets.OnNext((global::Sample.Paper)global::System.Convert.ToByte(value))")]
    [Arguments("""{ "type": "CheckBox", "isChecked": { "bind": "Count", "mode": "oneTime", "equals": 3 } }""", "EqualityComparer<int>.Default.Equals(viewModel.Count, 3);")]
    [Arguments("""{ "type": "CheckBox", "isChecked": { "bind": "Ink", "mode": "oneTime", "equals": "#3D6FB6" } }""", "EqualityComparer<uint>.Default.Equals(viewModel.Ink, 0xFF3D6FB6u);")]
    [Arguments("""{ "type": "CheckBox", "isChecked": { "bind": "Ink", "mode": "oneTime", "equals": 7 } }""", "EqualityComparer<uint>.Default.Equals(viewModel.Ink, 7u);")]
    [Arguments("""{ "type": "CheckBox", "isChecked": { "bind": "Typed", "equals": "a\"b", "invert": true } }""", "EqualityComparer<string>.Default.Equals(value, \"a\\\"b\")")]
    [Arguments("""{ "type": "CheckBox", "isChecked": { "bind": "Sheet", "mode": "oneTime", "equals": "a4" } }""", ".Default.Equals(viewModel.Sheet, global::Sample.Paper.A4)")]
    public async Task Binding_IsWritten(string root, string code)
    {
        var outcome = await WideModel.Run(root);

        await Assert.That(outcome.Ids).IsEmpty();
        await Assert.That(outcome.Errors).IsEmpty();
        await Assert.That(outcome.Generated).Contains(code);
    }

    /// <summary>Verifies that a binding that cannot be made is reported with the rule it breaks.</summary>
    /// <param name="root">The element.</param>
    /// <param name="id">The report's id.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("""{ "type": "Label", "text": { "bind": "Count", "equals": 3 } }""", "HUI010")]
    [Arguments("""{ "type": "CheckBox", "isChecked": { "bind": "Count", "equals": "three" } }""", "HUI005")]
    [Arguments("""{ "type": "CheckBox", "isChecked": { "bind": "Sheet", "equals": "square" } }""", "HUI005")]
    [Arguments("""{ "type": "CheckBox", "isChecked": { "bind": "Count", "mode": "twoWay", "equals": 3 } }""", "HUI011")]
    [Arguments("""{ "type": "CheckBox", "isChecked": { "bind": "Count", "equals": 3, "convert": "Sample.Wide.Text" } }""", "HUI031")]
    [Arguments("""{ "type": "Label", "text": { "bind": "Count" } }""", "HUI010")]
    [Arguments("""{ "type": "Label", "text": { "bind": "Ints" } }""", "HUI010")]
    [Arguments("""{ "type": "CheckBox", "isChecked": { "bind": "Count", "invert": true } }""", "HUI010")]
    [Arguments("""{ "type": "Label", "text": { "bind": "Typed", "invert": true } }""", "HUI010")]
    [Arguments("""{ "type": "Label", "text": { "bind": "FromBase", "invert": true } }""", "HUI010")]
    [Arguments("""{ "type": "Label", "text": { "bind": "Item" } }""", "HUI009")]
    [Arguments("""{ "type": "Label", "text": { "bind": "Shared" } }""", "HUI015")]
    [Arguments("""{ "type": "Label", "text": { "bind": "Hidden" } }""", "HUI009")]
    [Arguments("""{ "type": "Label", "text": { "bind": "Save" } }""", "HUI009")]
    [Arguments("""{ "type": "Label", "text": { "bind": "Nothing" } }""", "HUI009")]
    [Arguments("""{ "type": "Label", "text": { "bind": "FromBase", "mode": "twoWay" } }""", "HUI011")]
    [Arguments("""{ "type": "Slider", "value": { "bind": "OnlyDoubles", "mode": "twoWay" } }""", "HUI011")]
    [Arguments("""{ "type": "Slider", "value": { "bind": "Field", "mode": "twoWay" } }""", "HUI010")]
    [Arguments("""{ "type": "CheckBox", "isChecked": { "bind": "Ints", "mode": "twoWay" } }""", "HUI010")]
    [Arguments("""{ "type": "Slider", "value": { "bind": "Fixed", "mode": "twoWay" } }""", "HUI011")]
    [Arguments("""{ "type": "Slider", "value": { "bind": "Locked", "mode": "twoWay" } }""", "HUI011")]
    [Arguments("""{ "type": "Slider", "value": { "bind": "Sealed", "mode": "twoWay" } }""", "HUI011")]
    [Arguments("""{ "type": "Slider", "value": { "bind": "Pi", "mode": "twoWay" } }""", "HUI011")]
    [Arguments("""{ "type": "Slider", "value": { "bind": "Frozen", "mode": "twoWay" } }""", "HUI011")]
    [Arguments("""{ "type": "Label", "text": { "bind": "FromBase", "mode": "sideways" } }""", "HUI005")]
    [Arguments("""{ "type": "Label", "text": { "bind": "FromBase", "mode": 1 } }""", "HUI005")]
    [Arguments("""{ "type": "Label", "text": { "bind": 5 } }""", "HUI005")]
    [Arguments("""{ "type": "Label", "text": { "bind": "two words" } }""", "HUI005")]
    [Arguments("""{ "type": "Label", "text": { "bind": "FromBase", "colour": 1 } }""", "HUI021")]
    public async Task Binding_IsReported(string root, string id)
    {
        var outcome = await WideModel.Run(root);

        await Assert.That(outcome.Ids).Contains(id);
    }

    /// <summary>Verifies that a plain property read in one way is reported as read once, and in the one-time mode is not.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task OneWayOnAPlainProperty_IsReportedAsReadOnce()
    {
        var oneWay = await WideModel.Run("""{ "type": "Label", "text": { "bind": "FromBase" } }""");
        var oneTime = await WideModel.Run("""{ "type": "Label", "text": { "bind": "FromBase", "mode": "oneTime" } }""");

        await Assert.That(oneWay.Ids).Contains(Diagnostics.ReadOnce.Id);
        await Assert.That(oneTime.Ids).IsEmpty();
    }

    /// <summary>Verifies that a value that cannot change is read once with nothing to report, and one that may change is reported.</summary>
    /// <param name="member">The member.</param>
    /// <param name="isReported">Whether it is reported.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("Name", false)]
    [Arguments("Made", false)]
    [Arguments("Kept", false)]
    [Arguments("Constant", false)]
    [Arguments("Worked", true)]
    [Arguments("Set", true)]
    [Arguments("Free", true)]
    public async Task ValueThatCannotChange_IsReadOnceQuietly(string member, bool isReported)
    {
        const string source = """
            namespace Sample;

            public sealed record Question(string Name)
            {
                public const string Constant = "c";
                public readonly string Kept = "k";
                public string Free = "f";
                public string Made { get; } = "m";
                public string Worked => Free;
                public string Set { get; set; } = "s";
            }
            """;

        var outcome = await AnalyzerRun.Run(
            $$"""{ "class": "Sample.View", "viewModel": "Sample.Question", "root": { "type": "Label", "text": { "bind": "{{member}}" } } }""",
            source);

        await Assert.That(outcome.Errors).IsEmpty();
        await Assert.That(outcome.Ids.Contains(Diagnostics.ReadOnce.Id)).IsEqualTo(isReported);
    }

    /// <summary>Verifies that a binding in a layout with no view model is reported.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task NoViewModel_IsReported()
    {
        const string layout = """{ "class": "Sample.View", "root": { "type": "Label", "text": { "bind": "Title" } } }""";

        var outcome = await AnalyzerRun.Run(layout, WideModel.Source);

        await Assert.That(outcome.Ids).Contains(Diagnostics.NoViewModel.Id);
    }
}
