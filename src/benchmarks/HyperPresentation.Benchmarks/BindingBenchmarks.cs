// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.ComponentModel;
using BenchmarkDotNet.Attributes;
using HyperPresentation.Controls.Binding;

namespace HyperPresentation.Benchmarks;

/// <summary>
/// Measures a view with many bindings to the object a path gives, as a window has to the document it shows: showing another
/// object, and one change to one property. A subscription for each binding is measured beside the shared one a layout's view uses.
/// </summary>
public class BindingBenchmarks
{
    /// <summary>The bindings the view has.</summary>
    private const int Bindings = 300;

    /// <summary>The properties they share between them.</summary>
    private const int Properties = 60;

    /// <summary>The property that changes.</summary>
    private const string Changed = "Property7";

    /// <summary>The window, whose view follows each object separately for each binding.</summary>
    private readonly Window _separate = new();

    /// <summary>The window, whose view follows each object once.</summary>
    private readonly Window _shared = new();

    /// <summary>The two documents the first window shows in turn.</summary>
    private readonly Document[] _separateDocuments = [new(), new()];

    /// <summary>The two documents the second window shows in turn.</summary>
    private readonly Document[] _sharedDocuments = [new(), new()];

    /// <summary>The bindings.</summary>
    private readonly List<IDisposable> _links = [];

    /// <summary>The document shown.</summary>
    private int _shown;

    /// <summary>Makes the bindings of both views.</summary>
    [GlobalSetup]
    public void Setup()
    {
        _separate.Document = _separateDocuments[0];
        _shared.Document = _sharedDocuments[0];
        var properties = new FollowedProperties();
        for (var i = 0; i < Bindings; i++)
        {
            var name = $"Property{i % Properties}";
            var separate = PropertyChanges.Observe(_separate, nameof(Window.Document), static w => w.Document);
            _links.Add(BindingPaths.Then(separate, document => PropertyChanges.Observe(document, name, static d => d.Value), 0).Subscribe(new Sink()));
            var shared = properties.Observe(_shared, nameof(Window.Document), static w => w.Document);
            _links.Add(properties.Then(shared, name, static d => d.Value, 0).Subscribe(new Sink()));
        }
    }

    /// <summary>Ends the bindings.</summary>
    [GlobalCleanup]
    public void Cleanup()
    {
        foreach (var link in _links)
        {
            link.Dispose();
        }
    }

    /// <summary>Shows the other document with a subscription for each binding.</summary>
    [Benchmark(Baseline = true)]
    public void ShowOther_SeparateSubscriptions() => Show(_separate, _separateDocuments);

    /// <summary>Shows the other document with one subscription to each object.</summary>
    [Benchmark]
    public void ShowOther_SharedSubscription() => Show(_shared, _sharedDocuments);

    /// <summary>Reports a change of one property with a subscription for each binding.</summary>
    [Benchmark]
    public void ChangeOne_SeparateSubscriptions() => _separate.Document!.Report(Changed);

    /// <summary>Reports a change of one property with one subscription to each object.</summary>
    [Benchmark]
    public void ChangeOne_SharedSubscription() => _shared.Document!.Report(Changed);

    /// <summary>Shows the other document.</summary>
    /// <param name="window">The window.</param>
    /// <param name="documents">Its documents.</param>
    private void Show(Window window, Document[] documents)
    {
        _shown = 1 - _shown;
        window.Document = documents[_shown];
    }

    /// <summary>Something that takes the values.</summary>
    private sealed class Sink : IObserver<int>
    {
        /// <summary>The last value.</summary>
        private int _last;

        /// <inheritdoc/>
        public void OnNext(int value) => Volatile.Write(ref _last, value);

        /// <inheritdoc/>
        public void OnError(Exception error) => throw new InvalidOperationException("A binding failed.", error);

        /// <inheritdoc/>
        public void OnCompleted() => Volatile.Write(ref _last, 0);
    }

    /// <summary>The object the path starts at.</summary>
    private sealed class Window : INotifyPropertyChanged
    {
        /// <summary>The report of the only property, kept so reporting allocates nothing.</summary>
        private static readonly PropertyChangedEventArgs DocumentChanged = new(nameof(Document));

        /// <inheritdoc/>
        public event PropertyChangedEventHandler? PropertyChanged;

        /// <summary>Gets or sets the document shown.</summary>
        internal Document? Document
        {
            get;
            set
            {
                field = value;
                PropertyChanged?.Invoke(this, DocumentChanged);
            }
        }
    }

    /// <summary>The object the bindings read.</summary>
    private sealed class Document : INotifyPropertyChanged
    {
        /// <summary>The report of the property changed last.</summary>
        private PropertyChangedEventArgs _changed = new(Changed);

        /// <inheritdoc/>
        public event PropertyChangedEventHandler? PropertyChanged;

        /// <summary>Gets the value every property has.</summary>
        internal int Value { get; private set; }

        /// <summary>Reports a change.</summary>
        /// <param name="name">The property.</param>
        internal void Report(string name)
        {
            Value++;
            _changed = _changed.PropertyName == name ? _changed : new(name);
            PropertyChanged?.Invoke(this, _changed);
        }
    }
}
