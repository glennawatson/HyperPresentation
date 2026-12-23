// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Core.Accessibility;
using HyperPresentation.Testing;

namespace HyperPresentation.Automation.Tests;

/// <summary>Checks which elements each kind of query finds and how a query says what it looks for.</summary>
public sealed class UiQueryTests
{
    /// <summary>The name of the element the queries are tried on.</summary>
    private const string Name = "Save as";

    /// <summary>Verifies that a query by role takes the role, and the name when one is given.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ByRole_MatchesTheRoleAndTheName()
    {
        var button = ListedTree.Node(1, 0, AccessibleRole.Button, Name);

        await Assert.That(UiQuery.ByRole(AccessibleRole.Button).Matches(button)).IsTrue();
        await Assert.That(UiQuery.ByRole(AccessibleRole.Link).Matches(button)).IsFalse();
        await Assert.That(UiQuery.ByRole(AccessibleRole.Button, "save", false).Matches(button)).IsTrue();
        await Assert.That(UiQuery.ByRole(AccessibleRole.Button, "save", true).Matches(button)).IsFalse();
        await Assert.That(UiQuery.ByRole(AccessibleRole.Button, Name, true).Matches(button)).IsTrue();
        await Assert.That(UiQuery.ByRole(AccessibleRole.Link, Name, true).Matches(button)).IsFalse();
        await Assert.That(UiQuery.ByRole(AccessibleRole.Button, "Open", false).Matches(button)).IsFalse();
    }

    /// <summary>Verifies that a query by text finds what shows the words itself: not the window, the application or a field named by a label.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ByText_MatchesWhatShowsTheWordsItself()
    {
        var query = UiQuery.ByText("save", false);

        await Assert.That(query.Matches(ListedTree.Node(1, 0, AccessibleRole.Label, Name))).IsTrue();
        await Assert.That(query.Matches(ListedTree.Node(1, 0, AccessibleRole.Label, "Open"))).IsFalse();
        await Assert.That(query.Matches(ListedTree.Node(1, 0, AccessibleRole.Window, Name))).IsFalse();
        await Assert.That(query.Matches(ListedTree.Node(1, 0, AccessibleRole.Application, Name))).IsFalse();
        await Assert.That(query.Matches(ListedTree.Node(1, 0, AccessibleRole.Edit, Name) with { LabelledBy = 1 + 1 })).IsFalse();
        await Assert.That(UiQuery.ByText(Name, true).Matches(ListedTree.Node(1, 0, AccessibleRole.Label, Name))).IsTrue();
    }

    /// <summary>Verifies that a query by label finds only what a label names.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ByLabel_MatchesWhatALabelNames()
    {
        var field = ListedTree.Node(1, 0, AccessibleRole.Edit, Name) with { LabelledBy = 1 + 1 };

        await Assert.That(UiQuery.ByLabel("SAVE", false).Matches(field)).IsTrue();
        await Assert.That(UiQuery.ByLabel("SAVE", true).Matches(field)).IsFalse();
        await Assert.That(UiQuery.ByLabel(Name, true).Matches(field with { LabelledBy = -1 })).IsFalse();
    }

    /// <summary>Verifies that a query by identifier matches the whole identifier in the same capitals.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ById_MatchesTheWholeIdentifier()
    {
        var button = ListedTree.Node(1, 0, AccessibleRole.Button, Name) with { Identifier = "save" };

        await Assert.That(UiQuery.ById("save").Matches(button)).IsTrue();
        await Assert.That(UiQuery.ById("Save").Matches(button)).IsFalse();
        await Assert.That(UiQuery.ById("sav").Matches(button)).IsFalse();
    }

    /// <summary>Verifies that a query that was never made finds nothing, and that no query takes a missing element.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Default_MatchesNothing()
    {
        await Assert.That(default(UiQuery).Matches(ListedTree.Node(1, 0, AccessibleRole.Button, Name))).IsFalse();
        await Assert.That(default(UiQuery).Describe()).IsEqualTo("nothing");
        await Assert.That(static () => default(UiQuery).Matches(null!)).Throws<ArgumentNullException>();
    }

    /// <summary>Verifies that a query says what it looks for.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Describe_SaysWhatIsLookedFor()
    {
        await Assert.That(UiQuery.ByRole(AccessibleRole.Button).Describe()).IsEqualTo("Button");
        await Assert.That(UiQuery.ByRole(AccessibleRole.Button, Name, false).Describe()).IsEqualTo("Button \"Save as\"");
        await Assert.That(UiQuery.ByText(Name, false).Describe()).IsEqualTo("text \"Save as\"");
        await Assert.That(UiQuery.ByLabel(Name, false).Describe()).IsEqualTo("label \"Save as\"");
        await Assert.That(UiQuery.ById(Name).Describe()).IsEqualTo("id \"Save as\"");
    }

    /// <summary>Verifies that a query refuses words that are missing or empty.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Factories_RefuseEmptyWords()
    {
        await Assert.That(static () => UiQuery.ByRole(AccessibleRole.Button, string.Empty, false)).Throws<ArgumentException>();
        await Assert.That(static () => UiQuery.ByText(string.Empty, false)).Throws<ArgumentException>();
        await Assert.That(static () => UiQuery.ByLabel(null!, false)).Throws<ArgumentNullException>();
        await Assert.That(static () => UiQuery.ById(string.Empty)).Throws<ArgumentException>();
    }

    /// <summary>Verifies that the ways to look in a scope make the same queries, and refuse a missing scope.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ScopeExtensions_MakeTheQueries(CancellationToken cancellationToken)
    {
        await using var page = await UiPage.LaunchAsync(static () => new Controls.Elements.Column(), cancellationToken);
        IUiScope missing = null!;

        await Assert.That(page.GetByRole(AccessibleRole.Button).Query).IsEqualTo(UiQuery.ByRole(AccessibleRole.Button));
        await Assert.That(page.GetByRole(AccessibleRole.Button, Name).Query).IsEqualTo(UiQuery.ByRole(AccessibleRole.Button, Name, false));
        await Assert.That(page.GetByRole(AccessibleRole.Button, Name, true).Query).IsEqualTo(UiQuery.ByRole(AccessibleRole.Button, Name, true));
        await Assert.That(page.GetByText(Name).Query).IsEqualTo(UiQuery.ByText(Name, false));
        await Assert.That(page.GetByText(Name, true).Query).IsEqualTo(UiQuery.ByText(Name, true));
        await Assert.That(page.GetByLabel(Name).Query).IsEqualTo(UiQuery.ByLabel(Name, false));
        await Assert.That(page.GetByLabel(Name, true).Query).IsEqualTo(UiQuery.ByLabel(Name, true));
        await Assert.That(page.GetById(Name).Query).IsEqualTo(UiQuery.ById(Name));
        await Assert.That(page.GetById(Name).Scope).IsNull();
        await Assert.That(() => missing.GetByRole(AccessibleRole.Button)).Throws<ArgumentNullException>();
        await Assert.That(() => missing.GetByRole(AccessibleRole.Button, Name)).Throws<ArgumentNullException>();
        await Assert.That(() => missing.GetByText(Name)).Throws<ArgumentNullException>();
        await Assert.That(() => missing.GetByLabel(Name)).Throws<ArgumentNullException>();
        await Assert.That(() => missing.GetById(Name)).Throws<ArgumentNullException>();
    }

    /// <summary>Fuzzes names and words: an exact match is always a loose match too, a query by role never crosses roles, and describing never fails.</summary>
    [Test]
    [Category("Fuzz")]
    public void AnyWords_ExactImpliesLoose() =>
        Gen.Select(Gen.String[0, Name.Length], Gen.String[1, Name.Length], Gen.Enum<AccessibleRole>(), Gen.Enum<AccessibleRole>(), Gen.Int[-1, 1]).Sample(
            static (name, words, role, other, label) =>
            {
                var node = ListedTree.Node(1, 0, role, name) with { LabelledBy = label, Identifier = name };
                var exact = UiQuery.ByRole(role, words, true).Matches(node);
                var loose = UiQuery.ByRole(role, words, false).Matches(node);
                var crossed = other != role && UiQuery.ByRole(other, words, false).Matches(node);
                var text = UiQuery.ByText(words, false).Matches(node);
                var labelled = UiQuery.ByLabel(words, false).Matches(node);
                var described = UiQuery.ByRole(role, words, exact).Describe().Length > words.Length;
                return (!exact || loose) && !crossed && !(text && labelled) && described && UiQuery.ById(words).Matches(node) == (name == words);
            },
            iter: FuzzCounts.Iterations);
}
