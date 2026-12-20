// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.ComponentModel;
using System.Reflection;
using HyperPresentation.Controls.Elements;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests;

/// <summary>Tests that elements report each property that changes, and that each property has an observable of its own.</summary>
public sealed class ElementPropertyChangedTests
{
    /// <summary>A value a slider is set to.</summary>
    private const double Quarter = 0.25;

    /// <summary>Another value a slider is set to.</summary>
    private const double Half = 0.5;

    /// <summary>The pages a pager has.</summary>
    private const int Pages = 4;

    /// <summary>Gets every control that can be made without arguments.</summary>
    /// <returns>The controls' types.</returns>
    public static IEnumerable<Type> Controls()
    {
        foreach (var type in typeof(IElement).Assembly.GetExportedTypes())
        {
            if (type is { IsClass: true, IsAbstract: false } && typeof(IElement).IsAssignableFrom(type) && type.GetConstructor(Type.EmptyTypes) is not null)
            {
                yield return type;
            }
        }
    }

    /// <summary>Verifies that setting any property of a control raises the event with the property's name.</summary>
    /// <param name="control">The control's type.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [MethodDataSource(nameof(Controls))]
    public async Task SettingAProperty_ReportsItsName(Type control)
    {
        var silent = new List<string>();
        foreach (var property in Settings(control))
        {
            using var element = (IElement)Activator.CreateInstance(control)!;
            Fill(element, property);
            var names = new List<string?>();
            element.PropertyChanged += (_, change) => names.Add(change.PropertyName);
            var changed = Change(element, property);
            silent.AddRange(changed && names.Contains(property.Name) ? [] : [$"{property.Name} ({property.PropertyType}) {(changed ? "told nobody" : "never changed")}"]);
        }

        await Assert.That(silent).IsEmpty();
    }

    /// <summary>Verifies that every property a control lets be set has an observable.</summary>
    /// <param name="control">The control's type.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [MethodDataSource(nameof(Controls))]
    public async Task EveryProperty_HasAnObservable(Type control)
    {
        var missing = new List<string>();
        var own = control.Assembly.GetType($"{control.FullName}ObservableMixins");
        foreach (var property in Settings(control))
        {
            var getter = $"get_When{property.Name}Changed";
            if (own?.GetMethod(getter) is null && typeof(ElementObservableMixins).GetMethod(getter) is null)
            {
                missing.Add(property.Name);
            }
        }

        await Assert.That(missing).IsEmpty();
    }

    /// <summary>Verifies that a property's observable gives the value it has, then each new one, and stops once let go.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task PropertyObservable_GivesTheValueThenEachChange()
    {
        using var slider = new Slider { Maximum = 1, Step = 0, Value = Quarter };
        var values = new List<double>();
        using (slider.WhenValueChanged.SubscribeSafe(values.Add))
        {
            slider.Value = Half;
            slider.Value = Half;
            slider.IsEnabled = false;
        }

        slider.Value = 1;
        await Assert.That(values).IsEquivalentTo([Quarter, Half]);
    }

    /// <summary>Verifies a follower can dispose the control from its own signal, as a button that closes its window does, however many others follow it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task FollowerThatDisposesTheControl_EndsItForEveryFollower()
    {
        var slider = new Slider { Maximum = 1, Step = 0 };
        var told = new List<double>();
        var ended = 0;
        var closed = 0;
        using var closing = slider.ValueChanged.SubscribeSafe(_ =>
        {
            closed++;
            slider.Dispose();
        });
        using var following = slider.ValueChanged.SubscribeSafe(told.Add, static _ => { }, () => ended++);

        slider.Change(Quarter);
        slider.Change(Half);

        await Assert.That(closed).IsEqualTo(1);
        await Assert.That(ended).IsEqualTo(1);
        await Assert.That(told).DoesNotContain(Half);
    }

    /// <summary>Verifies that the properties every element has can be followed through the element interface.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SharedProperty_IsFollowedOnAnyElement()
    {
        using var row = new Row();
        row.Add(new Label());
        var values = new List<bool>();
        using var following = row.Children[0].WhenIsVisibleChanged.SubscribeSafe(values.Add);
        row.Children[0].IsVisible = false;
        await Assert.That(values).IsEquivalentTo([true, false]);
    }

    /// <summary>Verifies that following every property names each one that changed, and stops once let go.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task AnyProperty_IsFollowedByName()
    {
        using var slider = new Slider();
        var names = new List<string?>();
        using (slider.WhenAnyPropertyChanged.SubscribeSafe(change => names.Add(change.PropertyName)))
        {
            slider.Value = Half;
            slider.Width = 1;
        }

        slider.Height = 1;
        await Assert.That(names).IsEquivalentTo(new string?[] { nameof(Slider.Value), nameof(Slider.Width) });
    }

    /// <summary>Verifies that what the user does is reported as a property change too, with the new value already in place.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task UserChange_IsReportedBeforeItsSignal()
    {
        using var box = new CheckBox();
        var told = new List<string>();
        using var property = box.WhenIsCheckedChanged.SubscribeSafe(value => told.Add($"property {value}"));
        using var signal = box.IsCheckedChanged.SubscribeSafe(value => told.Add($"user {value}"));
        box.Toggle();
        await Assert.That(told).IsEquivalentTo(["property False", "property True", "user True"]);
    }

    /// <summary>Gives a control items in all its lists but the one under test, as an index or a choice can only move among items.</summary>
    /// <param name="element">The control.</param>
    /// <param name="tested">The property under test.</param>
    private static void Fill(IElement element, PropertyInfo tested)
    {
        switch (element)
        {
            case Pager pager:
            {
                pager.PageCount = Pages;
                break;
            }

            case RadioGroup group:
            {
                group.Add(new RadioButton());
                group.Add(new RadioButton());
                break;
            }

            case TabView tabs:
            {
                tabs.Add(new TabPage());
                tabs.Add(new TabPage());
                break;
            }

            case BlockList list when tested.Name != nameof(BlockList.Source):
            {
                list.Source = new GateBlockSource(BlockSamples.Blocks(Pages), Pages);
                break;
            }

            case MediaBar bar when tested.Name != nameof(MediaBar.Duration):
            {
                bar.Duration = TimeSpan.FromMinutes(Pages);
                break;
            }
        }

        foreach (var property in Settings(element.GetType()))
        {
            if (property.Name != tested.Name && property.PropertyType.IsGenericType && SampleValues.Of(property.PropertyType) is [var list, ..])
            {
                property.SetValue(element, list);
            }
        }
    }

    /// <summary>Sets a property to one value after another until it changes.</summary>
    /// <param name="element">The element.</param>
    /// <param name="property">The property.</param>
    /// <returns><see langword="true"/> when it changed.</returns>
    private static bool Change(IElement element, PropertyInfo property)
    {
        foreach (var value in SampleValues.Of(property.PropertyType))
        {
            var before = property.GetValue(element);
            property.SetValue(element, value);
            if (!Equals(before, property.GetValue(element)))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Gets the properties of a control an app sets: those not kept from designers.</summary>
    /// <param name="control">The control's type.</param>
    /// <returns>The properties.</returns>
    private static IEnumerable<PropertyInfo> Settings(Type control)
    {
        foreach (var property in control.GetProperties(BindingFlags.Public | BindingFlags.Instance))
        {
            if (property.SetMethod is { IsPublic: true } setter
                && !setter.ReturnParameter.GetRequiredCustomModifiers().Contains(typeof(System.Runtime.CompilerServices.IsExternalInit))
                && property.GetCustomAttribute<BrowsableAttribute>() is not { Browsable: false })
            {
                yield return property;
            }
        }
    }
}
