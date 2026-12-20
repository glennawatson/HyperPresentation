// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.ComponentModel;
using BenchmarkDotNet.Attributes;
using HyperPresentation.Controls.Binding;

namespace HyperPresentation.Benchmarks;

/// <summary>
/// Measures a view with many bindings to the object a path gives, as a window has to the document it shows: showing another
/// object, and one change to one property.
/// </summary>
public class BindingBenchmarks
{
    /// <summary>The bindings the view has.</summary>
    private const int Bindings = 300;

    /// <summary>The properties they share between them.</summary>
    private const int Properties = 60;

    /// <summary>The property that changes.</summary>
    private const string Changed = "Property7";

    /// <summary>The window the bindings start at.</summary>
    private readonly Window _window = new();

    /// <summary>The two documents the window shows in turn.</summary>
    private readonly Document[] _documents = [new(), new()];

    /// <summary>The bindings.</summary>
    private readonly List<IDisposable> _links = [];

    /// <summary>The document shown.</summary>
    private int _shown;

    /// <summary>Makes the bindings.</summary>
    [GlobalSetup]
    public void Setup()
    {
        _window.Document = _documents[0];
        for (var i = 0; i < Bindings; i++)
        {
            var name = $"Property{i % Properties}";
            var document = PropertyChanges.Observe(_window, nameof(Window.Document), static w => w.Document);
            _links.Add(PropertyChanges.Then(document, name, static d => d.Value, 0).Subscribe(new Sink()));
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

    /// <summary>Shows the other document, which every binding follows.</summary>
    [Benchmark]
    public void ShowOtherDocument()
    {
        _shown = 1 - _shown;
        _window.Document = _documents[_shown];
    }

    /// <summary>Reports a change of one property, which a few of the bindings follow.</summary>
    [Benchmark]
    public void ChangeOneProperty() => _window.Document!.Report(Changed);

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
