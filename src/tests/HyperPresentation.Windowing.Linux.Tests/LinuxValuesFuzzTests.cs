// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Text;
using CsCheck;
using HyperPresentation.Core.Accessibility;
using HyperPresentation.Platform.Linux;
using HyperPresentation.Platform.Linux.Accessibility.AtSpi;
using HyperPresentation.Platform.Linux.DBus;
using HyperPresentation.Testing;

namespace HyperPresentation.Windowing.Tests;

/// <summary>The small values and rules of the Linux layer, given numbers, names and paths no well behaved caller would send.</summary>
public sealed class LinuxValuesFuzzTests
{
    /// <summary>The largest alignment D-Bus asks for is this many doublings of one.</summary>
    private const int Alignments = 4;

    /// <summary>The largest position padded.</summary>
    private const int Far = 1 << 20;

    /// <summary>The most elements in a chain of parents.</summary>
    private const int MostDepth = 8;

    /// <summary>The number of the first element of a chain.</summary>
    private const int FirstElement = 10;

    /// <summary>Path pieces that make one path look like it is under another.</summary>
    private static readonly string[] Pieces = ["/", "org", "a11y", "//", "x", string.Empty];

    /// <summary>Gets a path made of pieces.</summary>
    private static Gen<string> Path { get; } = Gen.OneOf(Pieces).Array[0, 6].Select(string.Concat);

    /// <summary>Padding brings a position to the next multiple of an alignment and never a whole alignment further.</summary>
    [Test]
    public void Padding_ReachesTheNextMultiple() =>
        Gen.Select(Gen.Int[0, Far], Gen.Int[0, Alignments - 1], static (position, power) => new Aligned(position, 1 << power)).Sample(
            static aligned =>
            {
                var padding = DBusAlignment.Padding(aligned.Position, aligned.Alignment);
                var end = DBusAlignment.Align(aligned.Position, aligned.Alignment);
                return padding >= 0 && padding < aligned.Alignment && end == aligned.Position + padding && end % aligned.Alignment == 0;
            },
            iter: FuzzCounts.Iterations);

    /// <summary>A handler serves its own path, and the paths under it only when it takes those.</summary>
    [Test]
    public void MethodHandler_ServesItsPathAndWhatIsUnderIt() =>
        Gen.Select(Path, Path, Gen.Bool, static (own, asked, under) => new Served(own, asked, under)).Sample(
            static served =>
            {
                var handler = new DBusMethodHandler(served.Own, served.Under, static _ => { });
                var child = served.Under && served.Asked.StartsWith($"{served.Own}/", StringComparison.Ordinal);
                return handler.Serves(served.Asked) == (served.Asked == served.Own || child) && handler.Serves(served.Own);
            },
            iter: FuzzCounts.Iterations);

    /// <summary>What a selection offers is found by its exact type and by no other.</summary>
    [Test]
    public void SelectionPayload_FindsEachKindByItsType() =>
        Gen.Select(FuzzValues.Text, FuzzValues.Text, Gen.Byte.Array[0, MostDepth], static (text, asked, bytes) => new Offer(text ?? string.Empty, asked, bytes)).Sample(
            static offer =>
            {
                var text = SelectionPayload.Text(offer.Text);
                var picture = SelectionPayload.Picture(offer.Bytes);
                var path = $"/{offer.Text.Replace('\0', ' ')}";
                var files = SelectionPayload.Files([path]);
                var own = new SelectionPayload([new SelectionEntry(offer.Asked ?? string.Empty, offer.Bytes)]);
                var utf8 = Encoding.UTF8.GetBytes(offer.Text);
                return Array.TrueForAll(text.Entries, entry => entry.Data.AsSpan().SequenceEqual(utf8))
                    && text.Find(SelectionPayload.PreferredTextType) is not null
                    && picture.Find(SelectionPayload.ImageType) == offer.Bytes
                    && picture.Find(offer.Asked) == (offer.Asked == SelectionPayload.ImageType ? offer.Bytes : null)
                    && files.Find(FileUris.ListType) is { } list && Encoding.UTF8.GetString(list).StartsWith("file://", StringComparison.Ordinal)
                    && own.Find(offer.Asked ?? string.Empty) == offer.Bytes && own.Find(null) is null;
            },
            iter: FuzzCounts.Iterations);

    /// <summary>The attributes of an element name its heading level and place in a set only when it has them.</summary>
    [Test]
    public void Attributes_NameOnlyWhatTheElementHas() =>
        Gen.Select(FuzzValues.Int, FuzzValues.Int, FuzzValues.Int, FuzzValues.Text, static (level, position, size, landmark) => new Marks(level, position, size, landmark ?? string.Empty))
            .Sample(
                static marks =>
                {
                    var node = Element(FirstElement, -1, AccessibleRole.Paragraph, default) with
                    {
                        HeadingLevel = marks.Level, PositionInSet = marks.Position, SetSize = marks.Size, LandmarkType = marks.Landmark,
                    };
                    var attributes = AtSpiAttributes.For(node);
                    var member = new AtSpiMember(marks.Landmark, marks.Landmark, marks.Landmark, marks.Level > 0);
                    return attributes.ContainsKey("toolkit")
                        && attributes.ContainsKey("level") == (marks.Level > 0)
                        && attributes.ContainsKey("posinset") == (marks.Position > 0 && marks.Size > 0)
                        && attributes.ContainsKey("xml-roles") == (marks.Landmark.Length > 0)
                        && member == member with { } && member.IsProperty == (marks.Level > 0)
                        && new DBusArrayStart(marks.Position, marks.Size).ItemsStart == marks.Size;
                },
                iter: FuzzCounts.Iterations);

    /// <summary>
    /// Extents are the element's bounds measured from the screen, its window or its parent, whatever chain of parents it has, even one
    /// that goes round in a circle.
    /// </summary>
    [Test]
    public void Geometry_MeasuresFromTheAnchorAskedFor() =>
        Gen.Select(Gen.Enum<AccessibleRole>().Array[1, MostDepth], Gen.UInt[0, 4], Gen.Int[-1, MostDepth], static (roles, type, loop) => new Chain(roles, type, loop)).Sample(
            static chain =>
            {
                var nodes = new AccessibleNode[chain.Roles.Length];
                for (var i = 0; i < nodes.Length; i++)
                {
                    nodes[i] = Element(FirstElement + i, ParentOf(i, chain.Loop, nodes.Length), chain.Roles[i], new(i, i + i, 1, 1));
                }

                var tree = new ListedTree(nodes);
                var node = nodes[^1];
                var type = (AtSpiCoordinateType)chain.Type;
                var origin = AtSpiGeometry.OriginOf(tree, node, type);
                var extents = AtSpiGeometry.Extents(tree, node, type);
                var window = AtSpiGeometry.WindowOf(tree, node);
                var expected = type switch
                {
                    AtSpiCoordinateType.Window => window?.Bounds,
                    AtSpiCoordinateType.Parent => tree.Get(node.ParentId)?.Bounds,
                    _ => null,
                };
                return origin == new Origin(expected?.X ?? 0, expected?.Y ?? 0)
                    && extents.X == node.Bounds.X - origin.X && extents.Y == node.Bounds.Y - origin.Y
                    && (window is null || window.Role is AccessibleRole.Window or AccessibleRole.Dialog)
                    && AtSpiGeometry.WindowOf(tree, null!) is null;
            },
            iter: FuzzCounts.Iterations);

    /// <summary>Gets the parent of an element of a chain.</summary>
    /// <param name="index">The element's place in the chain.</param>
    /// <param name="loop">The element the first one names as its parent, or a number outside the chain.</param>
    /// <param name="length">The length of the chain.</param>
    /// <returns>The parent's number, or -1 for none.</returns>
    private static int ParentOf(int index, int loop, int length)
    {
        if (index > 0)
        {
            return FirstElement + index - 1;
        }

        return loop >= 0 && loop < length ? FirstElement + loop : -1;
    }

    /// <summary>Makes an element.</summary>
    /// <param name="id">Its number.</param>
    /// <param name="parent">Its parent's number.</param>
    /// <param name="role">What it is.</param>
    /// <param name="bounds">Where it is.</param>
    /// <returns>The element.</returns>
    private static AccessibleNode Element(int id, int parent, AccessibleRole role, AccessibleBounds bounds) =>
        new(id, parent, role, string.Empty, string.Empty, AccessibleStates.None, bounds, [], 0, 0, 0, string.Empty, [], null, 0);

    /// <summary>A tree of the elements listed.</summary>
    /// <param name="nodes">The elements.</param>
    private sealed class ListedTree(AccessibleNode[] nodes) : IAccessibleTree
    {
        /// <inheritdoc/>
        public int RootId => FirstElement;

        /// <inheritdoc/>
        public int FocusedId => -1;

        /// <inheritdoc/>
        public IObservable<AccessibleChange> Changes => throw new NotSupportedException();

        /// <inheritdoc/>
        public AccessibleNode? Get(int id) => Array.Find(nodes, node => node.Id == id);

        /// <inheritdoc/>
        public int HitTest(int x, int y) => -1;

        /// <inheritdoc/>
        public bool DoAction(int id, int action) => false;

        /// <inheritdoc/>
        public bool Focus(int id) => false;

        /// <inheritdoc/>
        public bool SetCaret(int id, int offset) => false;
    }

    /// <summary>A position and an alignment.</summary>
    /// <param name="Position">The position.</param>
    /// <param name="Alignment">The alignment.</param>
    private sealed record Aligned(int Position, int Alignment);

    /// <summary>A handler's path and a path asked for.</summary>
    /// <param name="Own">The handler's path.</param>
    /// <param name="Asked">The path asked for.</param>
    /// <param name="Under">Whether the handler takes the paths under it.</param>
    private sealed record Served(string Own, string Asked, bool Under);

    /// <summary>What is copied and asked for.</summary>
    /// <param name="Text">The text.</param>
    /// <param name="Asked">The type asked for.</param>
    /// <param name="Bytes">Some bytes.</param>
    private sealed record Offer(string Text, string? Asked, byte[] Bytes);

    /// <summary>The marks of an element.</summary>
    /// <param name="Level">The heading level.</param>
    /// <param name="Position">The place in the set.</param>
    /// <param name="Size">The size of the set.</param>
    /// <param name="Landmark">The landmark.</param>
    private sealed record Marks(int Level, int Position, int Size, string Landmark);

    /// <summary>A chain of elements, each the parent of the next.</summary>
    /// <param name="Roles">What each is.</param>
    /// <param name="Type">The coordinate type asked for.</param>
    /// <param name="Loop">The element the first one names as its parent, to close a circle.</param>
    private sealed record Chain(AccessibleRole[] Roles, uint Type, int Loop);
}
