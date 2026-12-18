// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Blocks;
using HyperPresentation.Controls.Elements;
using ReactiveUI.Primitives.Disposables;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks a block list follows a source whose blocks grow and change, and marks the sentence and word being read.</summary>
public sealed class BlockListChangingTests
{
    /// <summary>The blocks a source starts with.</summary>
    private const int Start = 25;

    /// <summary>The blocks after it grows.</summary>
    private const int Grown = 60;

    /// <summary>The blocks after it shrinks.</summary>
    private const int Shrunk = 3;

    /// <summary>A block to make current and to highlight.</summary>
    private const int Third = 2;

    /// <summary>A sentence colour.</summary>
    private const uint Green = 0xFF00A000;

    /// <summary>A word colour.</summary>
    private const uint Red = 0xFFC00000;

    /// <summary>A highlight colour.</summary>
    private const uint Blue = 0xFF0000C0;

    /// <summary>The characters of the sentence marked.</summary>
    private const int SentenceLength = 12;

    /// <summary>The characters of the word and of the highlight.</summary>
    private const int WordLength = 3;

    /// <summary>Where the highlight starts.</summary>
    private const int MarkStart = 6;

    /// <summary>The most changes in a generated sequence.</summary>
    private const int MostChanges = 8;

    /// <summary>The generated sequences.</summary>
    private const int Iterations = 40;

    /// <summary>Verifies an empty list shows what is added later, and a longer source keeps the place and current block.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Growing_ShowsNewBlocksAndKeepsThePlace()
    {
        using var source = new ChangingSource(0);
        using var fixture = new BlockListFixture(new BlockList { Source = source });
        var empty = fixture.List.Count;

        source.Change(0, Start);
        fixture.Settle();
        fixture.List.Current = Third;
        var first = fixture.Content.Store.Get(0)!.Text;
        source.Change(Start, Grown);
        var count = fixture.List.Count;
        fixture.Settle();
        fixture.List.ScrollToItem(Grown - 1);
        fixture.Settle();

        await Assert.That(empty).IsEqualTo(0);
        await Assert.That(first).IsEqualTo(ChangingSource.TextOf(0, 1));
        await Assert.That(count).IsEqualTo(Grown);
        await Assert.That(fixture.List.Current).IsEqualTo(Third);
        await Assert.That(fixture.Content.Store.Get(Grown - 1)!.Text).IsEqualTo(ChangingSource.TextOf(Grown - 1, source.Edition));
    }

    /// <summary>Verifies changed blocks are loaded again, the old text shown until then, and a shorter source brings the view within it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Changing_LoadsAgainAndShrinkingStaysWithinTheBlocks()
    {
        using var source = new ChangingSource(Grown);
        using var fixture = new BlockListFixture(new BlockList { Source = source });

        source.Change(0, Grown);
        fixture.Settle();
        var changed = fixture.Content.Store.Get(0)!.Text;
        fixture.List.Current = Grown - 1;
        fixture.Settle();
        source.Change(0, Shrunk);
        fixture.Settle();

        await Assert.That(changed).IsEqualTo(ChangingSource.TextOf(0, 1));
        await Assert.That(fixture.List.Count).IsEqualTo(Shrunk);
        await Assert.That(fixture.List.Current).IsEqualTo(Shrunk - 1);
        await Assert.That(fixture.List.FirstVisible).IsLessThan(Shrunk);
        await Assert.That(fixture.Content.Flow.Count).IsEqualTo(Shrunk);
    }

    /// <summary>Verifies a source let go is no longer watched.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ReplacedSource_IsNoLongerWatched()
    {
        using var source = new ChangingSource(Start);
        using var fixture = new BlockListFixture(new BlockList { Source = source });

        fixture.List.Source = null;
        source.Change(0, Grown);

        await Assert.That(fixture.List.Count).IsEqualTo(0);
    }

    /// <summary>Verifies changes not yet drawn add up, a source that reports after it is replaced is ignored, and one that fails is left as it was.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task LateAndFailedReports_LeaveTheListWhole()
    {
        var first = new HeldChanges();
        var second = new HeldChanges();
        using var fixture = new BlockListFixture(new BlockList { Source = first });

        first.Observer!.OnNext(new(0, Grown));
        first.Observer!.OnNext(new(Start, Shrunk));
        var together = fixture.List.Count;
        fixture.List.Source = second;
        first.Observer!.OnNext(new(0, Grown));
        var after = fixture.List.Count;
        second.Observer!.OnError(new InvalidOperationException("The source broke."));
        fixture.Settle();

        await Assert.That(together).IsEqualTo(Shrunk);
        await Assert.That(after).IsEqualTo(Start);
        await Assert.That(fixture.List.Count).IsEqualTo(Start);
    }

    /// <summary>Verifies the sentence, the highlights and the word are each drawn in their colour, and in the theme's when none is set.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SentenceWordAndHighlights_HaveTheirOwnColours()
    {
        using var source = new ChangingSource(Shrunk);
        using var fixture = new BlockListFixture(new BlockList { Source = source });
        var list = fixture.List;

        list.SentenceHighlight = new TextHighlight(0, 0, SentenceLength);
        list.WordHighlight = new TextHighlight(1, 0, WordLength);
        list.Highlights = [new(Third, MarkStart, WordLength)];
        fixture.Settle();
        var themed = fixture.Driver.Frame.Pixel((int)fixture.BoxOf(0).X + 1, (int)fixture.BoxOf(0).Y + 1);
        list.SentenceHighlightColor = Green;
        list.WordHighlightColor = Red;
        list.HighlightColor = Blue;
        fixture.Settle();

        await Assert.That(themed).IsNotEqualTo(fixture.Driver.Host.Look.Palette.View.Background);
        await Assert.That(fixture.Has(fixture.BoxOf(0), Green)).IsTrue();
        await Assert.That(fixture.Has(fixture.BoxOf(1), Red)).IsTrue();
        await Assert.That(fixture.Has(fixture.BoxOf(Third), Blue)).IsTrue();
        await Assert.That(fixture.Has(fixture.BoxOf(1), Green)).IsFalse();
        await Assert.That(list.SentenceHighlight).IsEqualTo(new TextHighlight(0, 0, SentenceLength));
        await Assert.That(list.WordHighlight).IsEqualTo(new TextHighlight(1, 0, WordLength));
        await Assert.That(list.SentenceHighlightColor).IsEqualTo(Green);
        await Assert.That(list.WordHighlightColor).IsEqualTo(Red);
        await Assert.That(list.HighlightColor).IsEqualTo(Blue);
    }

    /// <summary>Verifies any run of changes leaves the list's counts in step and its current block within them.</summary>
    [Test]
    public void AnyChanges_KeepTheListWithinItsBlocks() =>
        Gen.Select(Gen.Int[0, Grown], Gen.Int[0, Grown], Gen.Int[-1, Grown], Gen.Bool).Array[1, MostChanges].Sample(
            static changes =>
            {
                using var source = new ChangingSource(Start);
                using var fixture = new BlockListFixture(new BlockList { Source = source });
                var list = fixture.List;
                var good = true;
                foreach (var (first, count, current, paint) in changes)
                {
                    list.Current = current;
                    source.Change(first, count);
                    if (paint)
                    {
                        fixture.Settle();
                    }

                    good &= list.Count == count && fixture.Content.Flow.Count == count && list.Current < Math.Max(1, count);
                }

                fixture.Settle();
                return good && fixture.Content.Anchor <= Math.Max(0, list.Count - 1);
            },
            iter: Iterations,
            threads: 1);

    /// <summary>A source that keeps whoever watches it, so it can report to them at any time, as a careless source can.</summary>
    private sealed class HeldChanges : IChangingBlockSource, IObservable<BlockChange>
    {
        /// <inheritdoc/>
        public IObservable<BlockChange> Changes => this;

        /// <inheritdoc/>
        public int Count => Start;

        /// <inheritdoc/>
        public int GroupSize => Start;

        /// <summary>Gets the watcher.</summary>
        internal IObserver<BlockChange>? Observer { get; private set; }

        /// <inheritdoc/>
        public ValueTask<IReadOnlyList<TextBlock>> LoadAsync(int group, CancellationToken cancellationToken) => new([new TextBlock("held")]);

        /// <inheritdoc/>
        public IDisposable Subscribe(IObserver<BlockChange> observer)
        {
            Observer = observer;
            return EmptyDisposable.Instance;
        }
    }

    /// <summary>A source whose blocks name their number and the change that last wrote them.</summary>
    private sealed class ChangingSource : IChangingBlockSource, IDisposable
    {
        /// <summary>The blocks in a group.</summary>
        private const int Group = 10;

        /// <summary>Reports the changes.</summary>
        private readonly Signal<BlockChange> _changes = new();

        /// <summary>Initializes a new instance of the <see cref="ChangingSource"/> class.</summary>
        /// <param name="count">The number of blocks to start with.</param>
        internal ChangingSource(int count) => Count = count;

        /// <inheritdoc/>
        public IObservable<BlockChange> Changes => _changes;

        /// <inheritdoc/>
        public int Count { get; private set; }

        /// <inheritdoc/>
        public int GroupSize => Group;

        /// <summary>Gets the number of changes made.</summary>
        internal int Edition { get; private set; }

        /// <inheritdoc/>
        public void Dispose() => _changes.Dispose();

        /// <inheritdoc/>
        public ValueTask<IReadOnlyList<TextBlock>> LoadAsync(int group, CancellationToken cancellationToken)
        {
            var blocks = new List<TextBlock>();
            for (var i = group * Group; i < Math.Min(Count, (group + 1) * Group); i++)
            {
                blocks.Add(new(TextOf(i, Edition)));
            }

            return new(blocks);
        }

        /// <summary>Gets the text of a block as one change wrote it.</summary>
        /// <param name="index">The block.</param>
        /// <param name="edition">The change.</param>
        /// <returns>The text.</returns>
        internal static string TextOf(int index, int edition) => $"Block {index} of edition {edition} with words to read";

        /// <summary>Changes the number of blocks and says so.</summary>
        /// <param name="first">The first block that differs.</param>
        /// <param name="count">The number of blocks.</param>
        internal void Change(int first, int count)
        {
            Edition++;
            Count = count;
            _changes.OnNext(new(first, count));
        }
    }
}
