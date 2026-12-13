// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using BenchmarkDotNet.Attributes;
using HyperPresentation.Controls.Binding;
using HyperPresentation.Controls.Elements;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.Benchmarks;

/// <summary>Measures opening a row of a list view bound to view model items, which gives the row's item to a view model method.</summary>
public class ItemListBenchmarks
{
    /// <summary>The number of rows.</summary>
    private const int Rows = 64;

    /// <summary>The list view.</summary>
    private ListView _view = null!;

    /// <summary>The rows bound to the items.</summary>
    private ItemList<string> _rows = null!;

    /// <summary>Follows the opened rows.</summary>
    private IDisposable _opening = null!;

    /// <summary>The number of items opened.</summary>
    private int _opened;

    /// <summary>Binds the rows and follows their opening.</summary>
    [GlobalSetup]
    public void Setup()
    {
        var items = new string[Rows];
        for (var i = 0; i < items.Length; i++)
        {
            items[i] = $"Row {i}";
        }

        _view = new();
        _rows = ItemLists.Bind(_view, Signal.Return<IEnumerable<string?>?>(items), static item => item, static _ => { });
        _opening = _rows.FollowActivation(Open, static _ => { });
        _view.Choose(Rows / (1 + 1));
    }

    /// <summary>Lets the rows and the list go.</summary>
    [GlobalCleanup]
    public void Cleanup()
    {
        _opening.Dispose();
        _rows.Dispose();
        _view.Dispose();
    }

    /// <summary>Opens the chosen row, which hands its item to the method.</summary>
    /// <returns>The number of items opened so far.</returns>
    [Benchmark]
    public int OpenRow()
    {
        _view.Activate();
        return _opened;
    }

    /// <summary>Takes an opened item, as a view model's method would.</summary>
    /// <param name="item">The item.</param>
    private void Open(string item) => _opened += item.Length > 0 ? 1 : 0;
}
