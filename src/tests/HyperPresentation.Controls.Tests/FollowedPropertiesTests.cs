// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.ComponentModel;
using HyperPresentation.Controls.Binding;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks how a view follows the properties it is bound to.</summary>
public sealed class FollowedPropertiesTests
{
    /// <summary>A value set after the first.</summary>
    private const int Later = 5;

    /// <summary>The value of the second object.</summary>
    private const int Other = 9;

    /// <summary>The value given while there is no object.</summary>
    private const int Fallback = -1;

    /// <summary>Verifies that bindings to one object listen to it once, each hears only its own property, and the last to go stops listening.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Observe_ListensToAnObjectOnceForAllItsBindings()
    {
        var model = new Model();
        var properties = new FollowedProperties();
        var values = new List<int>();
        var others = new List<int>();
        var first = properties.Observe(model, nameof(Model.Value), static m => m.Value).SubscribeSafe(values.Add, Fail);
        var second = properties.Observe(model, nameof(Model.Extra), static m => m.Extra).SubscribeSafe(others.Add, Fail);
        var listening = model.Listeners;

        model.Set(Later);
        first.Dispose();
        first.Dispose();
        model.Set(Other);
        var listeningAfterOne = model.Listeners;
        second.Dispose();

        await Assert.That(listening).IsEqualTo(1);
        await Assert.That(values).IsEquivalentTo([0, Later]);
        await Assert.That(others).IsEquivalentTo([0]);
        await Assert.That(listeningAfterOne).IsEqualTo(1);
        await Assert.That(model.Listeners).IsEqualTo(0);
    }

    /// <summary>Verifies that a report naming no property reaches every binding.</summary>
    /// <param name="name">The name reported.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(null)]
    [Arguments("")]
    public async Task Observe_ReadsEveryPropertyWhenNoneIsNamed(string? name)
    {
        var model = new Model();
        var properties = new FollowedProperties();
        var reads = 0;
        using var first = properties.Observe(model, nameof(Model.Value), static m => m.Value).SubscribeSafe(_ => reads++, Fail);
        using var second = properties.Observe(model, nameof(Model.Extra), static m => m.Extra).SubscribeSafe(_ => reads++, Fail);
        var before = reads;

        model.Report(name);

        await Assert.That(reads).IsEqualTo(before + before);
    }

    /// <summary>Verifies that an object that reports no changes gives its value once.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Observe_ReadsAnObjectThatReportsNothingOnce()
    {
        var values = new List<int>();
        using var link = new FollowedProperties().Observe("four", nameof(string.Length), static text => text.Length).SubscribeSafe(values.Add, Fail);

        await Assert.That(values).IsEquivalentTo(["four".Length]);
    }

    /// <summary>Verifies that a path shows the latest object only, gives the fallback for none, and lets go of each object it leaves.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Then_FollowsTheLatestObjectOnly()
    {
        var first = new Model();
        var second = new Model();
        second.Set(Other);
        using var owners = new Signal<Model?>();
        var values = new List<int>();
        var link = new FollowedProperties().Then(owners, nameof(Model.Value), static m => m.Value, Fallback).SubscribeSafe(values.Add, Fail);

        owners.OnNext(first);
        owners.OnNext(first);
        owners.OnNext(second);
        first.Set(Later);
        var listenersLeft = first.Listeners;
        owners.OnNext(null);
        owners.OnNext(second);
        owners.OnCompleted();
        second.Set(Later);
        link.Dispose();
        second.Set(Other);

        await Assert.That(values).IsEquivalentTo([0, 0, Other, Fallback, Other, Later]);
        await Assert.That(listenersLeft).IsEqualTo(0);
        await Assert.That(second.Listeners).IsEqualTo(0);
    }

    /// <summary>Verifies that a failure of the path, or to read the property, ends the binding once and lets go of the object.</summary>
    /// <param name="pathFails">Whether the path fails, or else the property.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task Then_EndsAtTheFirstFailure(bool pathFails)
    {
        var model = new Model();
        using var owners = new Signal<Model?>();
        var errors = new List<Exception>();
        var values = new List<int>();
        using var link = new FollowedProperties()
            .Then(owners, nameof(Model.Value), static m => m.Value == Later ? throw new InvalidOperationException("Unreadable.") : m.Value, Fallback)
            .SubscribeSafe(values.Add, errors.Add);
        owners.OnNext(model);

        if (pathFails)
        {
            owners.OnError(new InvalidOperationException("No path."));
        }
        else
        {
            model.Set(Later);
            owners.OnNext(new());
        }

        model.Set(Other);

        await Assert.That(errors.Count).IsEqualTo(1);
        await Assert.That(values).IsEquivalentTo([0]);
        await Assert.That(model.Listeners).IsEqualTo(0);
    }

    /// <summary>Verifies that a binding that ends while its path is being subscribed lets go of the path, and takes nothing more.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Then_LetsGoOfAPathThatFailsAtOnce()
    {
        var model = new Model();
        var path = new FailsAtOnce(model);
        var errors = 0;
        using var link = new FollowedProperties().Then(path, nameof(Model.Value), static m => m.Value, Fallback).SubscribeSafe(static _ => { }, _ => errors++);

        await Assert.That(errors).IsEqualTo(1);
        await Assert.That(path.IsLeft).IsTrue();
        await Assert.That(model.Listeners).IsEqualTo(0);
    }

    /// <summary>Verifies that a binding may end another while a report is handed out, and the one ended hears nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task OnChanged_SkipsABindingEndedByAnother()
    {
        var model = new Model();
        var properties = new FollowedProperties();
        IDisposable? second = null;
        using var first = properties.Observe(model, nameof(Model.Value), static m => m.Value).SubscribeSafe(value => EndAfter(value, second), Fail);
        var values = new List<int>();
        second = properties.Observe(model, nameof(Model.Value), static m => m.Value).SubscribeSafe(values.Add, Fail);

        model.Set(Later);

        await Assert.That(values).IsEquivalentTo([0]);
    }

    /// <summary>Ends a binding once a value has changed.</summary>
    /// <param name="value">The value.</param>
    /// <param name="binding">The binding.</param>
    private static void EndAfter(int value, IDisposable? binding)
    {
        if (value == Later)
        {
            binding?.Dispose();
        }
    }

    /// <summary>Fails the test for a binding that should not fail.</summary>
    /// <param name="error">The failure.</param>
    /// <exception cref="InvalidOperationException">Always.</exception>
    private static void Fail(Exception error) => throw new InvalidOperationException("The binding failed.", error);

    /// <summary>An object with two properties that counts who listens.</summary>
    private sealed class Model : INotifyPropertyChanged
    {
        /// <summary>The listeners.</summary>
        private PropertyChangedEventHandler? _handlers;

        /// <inheritdoc/>
        public event PropertyChangedEventHandler? PropertyChanged
        {
            add => _handlers += value;
            remove => _handlers -= value;
        }

        /// <summary>Gets the first property.</summary>
        internal int Value { get; private set; }

        /// <summary>Gets the second property, which never changes.</summary>
        internal int Extra { get; }

        /// <summary>Gets how many listen.</summary>
        internal int Listeners => _handlers?.GetInvocationList().Length ?? 0;

        /// <summary>Changes the first property.</summary>
        /// <param name="value">The value.</param>
        internal void Set(int value)
        {
            Value = value;
            Report(nameof(Value));
        }

        /// <summary>Reports a change.</summary>
        /// <param name="name">The property, or none for all.</param>
        internal void Report(string? name) => _handlers?.Invoke(this, new(name));
    }

    /// <summary>A path that gives an object and fails while it is being subscribed.</summary>
    /// <param name="model">The object.</param>
    private sealed class FailsAtOnce(Model model) : IObservable<Model?>, IDisposable
    {
        /// <summary>Gets a value indicating whether the subscription was ended.</summary>
        internal bool IsLeft { get; private set; }

        /// <inheritdoc/>
        public IDisposable Subscribe(IObserver<Model?> observer)
        {
            observer.OnNext(model);
            observer.OnError(new InvalidOperationException("No path."));
            observer.OnNext(model);
            return this;
        }

        /// <inheritdoc/>
        public void Dispose() => IsLeft = true;
    }
}
