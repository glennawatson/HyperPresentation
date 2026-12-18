// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Core.Accessibility;
using HyperPresentation.Testing;

namespace HyperPresentation.Core.Tests.Accessibility;

/// <summary>
/// Checks the promises every <see cref="IAccessibleTree"/> makes, on the tree the tests share. The interface holds no code of its own, so the
/// promises are checked on an implementation: a tree answers for any id or place without throwing, and what it gives agrees with itself.
/// </summary>
public sealed class IAccessibleTreeFuzzTests
{
    /// <summary>The most subscriptions made in a fuzzer.</summary>
    private const int MostSubscriptions = 5;

    /// <summary>The ids the shared tree holds: the application, the window, the page and the two lines.</summary>
    private static readonly int[] KnownIds =
        [FakeAccessibleTree.ApplicationId, FakeAccessibleTree.WindowId, FakeAccessibleTree.PageId, FakeAccessibleTree.FirstLineId, FakeAccessibleTree.SecondLineId];

    /// <summary>Fuzzes lookup: any id gives nothing or the node of that id, whose children name it as their parent.</summary>
    [Test]
    [Category("Fuzz")]
    public void Get_AnyId_GivesNothingOrTheNodeOfThatIdWithChildrenThatNameItAsParent() =>
        FuzzValues.Int.Sample(
            static id =>
            {
                var tree = Tree();
                var node = tree.Get(id);
                if (node is null)
                {
                    if (Array.IndexOf(KnownIds, id) >= 0)
                    {
                        throw new InvalidOperationException($"The tree has no node {id}.");
                    }

                    return;
                }

                if (node.Id != id || Array.Exists(node.Children, child => tree.Get(child)?.ParentId != id))
                {
                    throw new InvalidOperationException($"Node {id} is not what the tree says it is.");
                }
            },
            iter: FuzzCounts.Iterations);

    /// <summary>Fuzzes hit testing: any place gives no node or a node of the tree whose bounds hold the place.</summary>
    [Test]
    [Category("Fuzz")]
    public void HitTest_AnyPlace_GivesNothingOrANodeThatHoldsIt() =>
        Gen.Select(FuzzValues.Int, FuzzValues.Int).Sample(
            static (x, y) =>
            {
                var tree = Tree();
                var hit = tree.HitTest(x, y);
                if (hit < 0)
                {
                    return;
                }

                var bounds = tree.Get(hit)?.Bounds ?? throw new InvalidOperationException($"The hit {hit} is not in the tree.");
                if (x < bounds.X || y < bounds.Y || (long)x >= (long)bounds.X + bounds.Width || (long)y >= (long)bounds.Y + bounds.Height)
                {
                    throw new InvalidOperationException($"The hit {hit} does not hold ({x}, {y}).");
                }
            },
            iter: FuzzCounts.Iterations);

    /// <summary>Fuzzes the commands: any id and number are answered with a yes or a no and never an exception, and only a node of the tree takes focus.</summary>
    [Test]
    [Category("Fuzz")]
    public void Commands_AnyIdAndNumber_AreAnsweredAndOnlyANodeTakesFocus() =>
        Gen.Select(FuzzValues.Int, FuzzValues.Int).Sample(
            static (id, number) =>
            {
                var tree = Tree();
                var exists = tree.Get(id) is not null;
                _ = tree.DoAction(id, number);
                _ = tree.SetCaret(id, number);
                if (tree.Focus(id) != exists || tree.Get(tree.RootId) is null || tree.Get(tree.FocusedId) is null)
                {
                    throw new InvalidOperationException("The tree took focus for an id that is not in it, or its root or focus is missing.");
                }
            },
            iter: FuzzCounts.Iterations);

    /// <summary>Fuzzes the change stream: any number of subscriptions can be made and released, and none of them is told of a change that did not happen.</summary>
    [Test]
    [Category("Fuzz")]
    public void Changes_AnySubscriptions_CanBeMadeAndReleased() =>
        Gen.Int[0, MostSubscriptions].Sample(
            static count =>
            {
                var tree = Tree();
                var observer = new Counter();
                for (var i = 0; i < count; i++)
                {
                    using var subscription = tree.Changes.Subscribe(observer);
                }

                if (observer.Told != 0)
                {
                    throw new InvalidOperationException("A subscriber was told of a change that did not happen.");
                }
            },
            iter: FuzzCounts.Iterations);

    /// <summary>Makes the tree the tests share.</summary>
    /// <returns>The tree.</returns>
    private static FakeAccessibleTree Tree() => new();

    /// <summary>An observer that counts what it is told.</summary>
    private sealed class Counter : IObserver<AccessibleChange>
    {
        /// <summary>Gets how many changes the observer was told of.</summary>
        internal int Told { get; private set; }

        /// <inheritdoc/>
        public void OnNext(AccessibleChange value) => Told++;

        /// <inheritdoc/>
        public void OnError(Exception error)
        {
            // The stream never fails, so there is nothing to do.
        }

        /// <inheritdoc/>
        public void OnCompleted()
        {
            // The stream never ends, so there is nothing to do.
        }
    }
}
