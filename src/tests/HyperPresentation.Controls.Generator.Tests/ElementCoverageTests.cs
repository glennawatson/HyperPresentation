// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Generator.Tests;

/// <summary>Checks that every element and every kind of value a layout can hold turns into C# that compiles.</summary>
public sealed class ElementCoverageTests
{
    /// <summary>A layout that uses every element with literal values of every shape: enums, dates, colours, lists, nested lists and tree items.</summary>
    private const string EveryElement = """
        {
          "type": "Column",
          "children": [
            { "type": "ToolBar", "children": [ { "type": "ToolButton", "glyph": "plus", "toolTip": "Add", "isToggle": true } ] },
            { "type": "InfoBar", "kind": "warning", "title": "Offline", "message": "Changes sync later.", "isClosable": false },
            { "type": "Switch", "text": "Dark", "isOn": true },
            { "type": "Link", "text": "Help", "target": "https://example.org" },
            { "type": "BusyIndicator", "text": "Loading", "isActive": true },
            { "type": "TextField", "kind": "password", "placeholder": "Secret" },
            { "type": "TextField", "kind": "multiLine", "rows": 3, "columns": 30 },
            { "type": "TextField", "mask": "(000) 000-0000" },
            { "type": "ShortcutField", "text": "Save shortcut", "placeholder": "Press a shortcut" },
            { "type": "StepIndicator", "steps": [ "Choose file", "Options", "Save" ], "current": 1, "isLinear": false },
            { "type": "Carousel", "selectedIndex": 1, "isLooping": true, "children": [ { "type": "Label", "text": "One" }, { "type": "Label", "text": "Two" } ] },
            {
              "type": "NavigationView", "selectedIndex": 1, "isPaneOpen": true,
              "children": [
                { "type": "TabPage", "header": "General", "children": [ { "type": "Label", "text": "General" } ] },
                { "type": "TabPage", "header": "Reading", "children": [ { "type": "Label", "text": "Reading" } ] }
              ]
            },
            {
              "type": "DockPanel",
              "children": [
                { "type": "Label", "text": "Top", "dock": "top" },
                { "type": "Label", "text": "Side", "dock": "left" },
                { "type": "Grid", "columns": 3, "isUniform": true, "children": [ { "type": "Button", "text": "1" }, { "type": "Button", "text": "2" } ] }
              ]
            },
            { "type": "TextField", "isReadOnly": true, "error": "Use letters only", "suggestions": [ "Reading guide", "Release notes" ] },
            { "type": "TimePicker", "time": "14:30", "minuteStep": 15 },
            { "type": "MenuButton", "text": "Export", "isSplit": true, "glyph": "plus", "children": [ { "type": "MenuItem", "text": "As PDF" } ] },
            { "type": "RadioGroup", "selectedIndex": 0, "children": [ { "type": "RadioButton", "text": "Small" } ] },
            { "type": "CheckBox", "text": "All", "isIndeterminate": true },
            { "type": "NumberBox", "value": 12, "minimum": 8, "maximum": 28, "step": 2, "decimals": 0 },
            { "type": "RichLabel", "text": "See the **guide** or run `hyper` and [read more](help)." },
            { "type": "RangeSlider", "minimum": 1, "maximum": 40, "lower": 3, "upper": 12, "showTicks": true, "isUpperActive": false },
            { "type": "MediaBar", "position": "00:01:23", "duration": "01:04:56", "isPlaying": true, "stepSeconds": 10, "playText": "Play", "pauseText": "Pause", "seekText": "Seek", "ofText": "of" },
            { "type": "SegmentedControl", "items": [ "Day", "Week" ], "selectedIndex": 1 },
            {
              "type": "Expander", "header": "More", "isExpanded": true,
              "children": [ { "type": "Grid", "columns": 2, "children": [ { "type": "Label", "text": "Name" }, { "type": "TextField" } ] } ]
            },
            {
              "type": "SplitView", "position": 0.3, "isStacked": false, "grow": 1,
              "children": [
                { "type": "TreeView", "roots": [ "Leaf", { "text": "Folder", "children": [ "Inner", { "text": "Deeper", "children": [ "Leaf" ] } ] } ] },
                { "type": "Table", "columns": [ "Name", "Pages" ], "rows": [ [ "Guide", "12" ], [ "Notes", "3" ] ], "sortColumn": 0, "sortDescending": true }
              ]
            },
            {
              "type": "CalendarView", "selectedDate": "2026-03-15", "month": "2026-03-01", "isRange": true, "rangeEnd": "2026-03-20",
              "markedDates": [ "2026-03-02", "2026-03-09" ], "blockedDates": [ "2026-03-10" ]
            },
            { "type": "DatePicker", "date": "2026-03-15", "placeholder": "Pick a day", "isRange": true, "endDate": "2026-03-20", "markedDates": [ "2026-03-02" ], "blockedDates": [ "2026-03-10" ] },
            { "type": "ColorPicker", "colors": [ "#3D6FB6", "#FF2F8C8C", 4278190080, "#a0b1c9" ], "colorNames": [ "Blue", "Teal", "Black", "Mist" ], "selectedColor": "#3D6FB6", "columns": 3 },
            { "type": "ImageView", "description": "A logo" },
            { "type": "Spacer" },
            { "type": "StatusBar", "children": [ { "type": "Label", "text": "Ready" } ] }
          ]
        }
        """;

    /// <summary>A view model with members of the new elements' value types, observed, observing and called.</summary>
    private const string RichModel = """
        namespace Sample;

        using HyperPresentation.Controls.Elements;

        public sealed class Rich
        {
            public ReactiveUI.Primitives.Signals.Signal<System.DateOnly?> Due { get; } = new();
            public ReactiveUI.Primitives.Signals.Signal<uint> Accent { get; } = new();
            public ReactiveUI.Primitives.Signals.Signal<double> Split { get; } = new();
            public ReactiveUI.Primitives.Signals.Signal<double> From { get; } = new();
            public ReactiveUI.Primitives.Signals.Signal<double> To { get; } = new();
            public ReactiveUI.Primitives.Signals.Signal<bool> Open { get; } = new();
            public System.IObservable<System.Collections.Generic.IReadOnlyList<TreeNode>> Chapters { get; } = null!;
            public System.IObservable<System.Collections.Generic.IReadOnlyList<System.Collections.Generic.IReadOnlyList<string>>> Documents { get; } = null!;
            public System.IObservable<ImagePixels?> Cover { get; } = null!;
            public System.IObservable<System.Collections.Generic.IReadOnlyList<HyperPresentation.Controls.PropertyEditing.PropertyItem>> Settings { get; } = null!;
            public void Apply(HyperPresentation.Controls.PropertyEditing.PropertyItem edit) { }
            public System.IObservable<string> Help { get; } = null!;
            public ReactiveUI.Primitives.Signals.Signal<System.TimeSpan> Place { get; } = new();
            public System.IObservable<System.TimeSpan> Length { get; } = null!;
            public ReactiveUI.Primitives.Signals.Signal<bool> Playing { get; } = new();
            public void Seek(System.TimeSpan position) { }
            public void Follow(string target) { }
            public void Read(TreeNode node) { }
            public void Order(TableSort sort) { }
            public void Activate(int row) { }
        }
        """;

    /// <summary>Verifies that a layout of every element compiles with no problems.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task EveryElement_Compiles()
    {
        var outcome = await GeneratorRun.Run(GeneratorRun.Layout(EveryElement), GeneratorRun.Model);

        await Assert.That(outcome.Ids).IsEmpty();
        await Assert.That(outcome.Errors).IsEmpty();
        await Assert.That(outcome.Generated).Contains("new global::System.DateOnly(2026, 3, 15)");
        await Assert.That(outcome.Generated).Contains("0xFF3D6FB6u");
        await Assert.That(outcome.Generated).Contains("new global::System.TimeOnly(14, 30)");
    }

    /// <summary>Verifies that the new elements' values bind both ways and their signals reach view model methods.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task RichBindings_Compile()
    {
        const string root = """
            {
              "type": "Column",
              "children": [
                { "type": "DatePicker", "date": { "bind": "Due", "mode": "twoWay" } },
                { "type": "ColorPicker", "selectedColor": { "bind": "Accent", "mode": "twoWay" } },
                { "type": "Expander", "header": "More", "isExpanded": { "bind": "Open", "mode": "twoWay" } },
                {
                  "type": "SplitView", "position": { "bind": "Split", "mode": "twoWay" },
                  "children": [
                    { "type": "TreeView", "roots": { "bind": "Chapters" }, "activated": "Read" },
                    { "type": "Table", "rows": { "bind": "Documents" }, "sorted": "Order", "activated": "Activate" }
                  ]
                },
                { "type": "ImageView", "image": { "bind": "Cover" } },
                { "type": "PropertyGrid", "properties": { "bind": "Settings" }, "edited": "Apply" },
                { "type": "RangeSlider", "lower": { "bind": "From", "mode": "twoWay" }, "upper": { "bind": "To", "mode": "twoWay" } },
                { "type": "RichLabel", "text": { "bind": "Help" }, "linkActivated": "Follow" },
                {
                  "type": "MediaBar", "position": { "bind": "Place", "mode": "twoWay" }, "duration": { "bind": "Length" },
                  "isPlaying": { "bind": "Playing", "mode": "twoWay" }, "positionChanged": "Seek"
                }
              ]
            }
            """;

        const string layout = $$"""{ "class": "Sample.View", "viewModel": "Sample.Rich", "root": {{root}} }""";
        var outcome = await GeneratorRun.Run(layout, RichModel);

        await Assert.That(outcome.Ids).IsEmpty();
        await Assert.That(outcome.Errors).IsEmpty();
    }

    /// <summary>Verifies that a value that cannot be a date, a colour or a tree item is reported where it is.</summary>
    /// <param name="root">The root element.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("""{ "type": "DatePicker", "date": "15/03/2026" }""")]
    [Arguments("""{ "type": "DatePicker", "date": "2026-02-30" }""")]
    [Arguments("""{ "type": "TimePicker", "time": "25:00" }""")]
    [Arguments("""{ "type": "ColorPicker", "selectedColor": "blue" }""")]
    [Arguments("""{ "type": "ColorPicker", "selectedColor": "#12345" }""")]
    [Arguments("""{ "type": "ColorPicker", "selectedColor": "#00000/" }""")]
    [Arguments("""{ "type": "ColorPicker", "selectedColor": "#00000:" }""")]
    [Arguments("""{ "type": "ColorPicker", "selectedColor": "#00000G" }""")]
    [Arguments("""{ "type": "ColorPicker", "selectedColor": "#00000`" }""")]
    [Arguments("""{ "type": "ColorPicker", "selectedColor": "#00000g" }""")]
    [Arguments("""{ "type": "Label", "text": {} }""")]
    [Arguments("""{ "type": "Label", "text": [] }""")]
    [Arguments("""{ "type": "Label", "text": 5 }""")]
    [Arguments("""{ "type": "Label", "text": true }""")]
    [Arguments("""{ "type": "Label", "text": false }""")]
    [Arguments("""{ "type": "Switch", "isOn": "yes" }""")]
    [Arguments("""{ "type": "Switch", "isOn": null }""")]
    [Arguments("""{ "type": "TreeView", "roots": [ { "children": [] } ] }""")]
    [Arguments("""{ "type": "Table", "rows": [ "not a row" ] }""")]
    public async Task BadValue_IsReported(string root)
    {
        var outcome = await GeneratorRun.Run(GeneratorRun.Layout(root), GeneratorRun.Model);

        await Assert.That(outcome.Ids).Contains("HUI005");
    }
}
