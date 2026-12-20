// SPDX-License-Identifier: GPL-3.0-or-later
//
// Copyright (C) 2026 Tudor Carean
//
// This program is free software: you can redistribute it and/or modify
// it under the terms of the GNU General Public License as published by
// the Free Software Foundation, either version 3 of the License, or
// (at your option) any later version.
//
// This program is distributed in the hope that it will be useful,
// but WITHOUT ANY WARRANTY; without even the implied warranty of
// MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
// GNU General Public License for more details.
//
// You should have received a copy of the GNU General Public License
// along with this program.  If not, see <https://www.gnu.org/licenses/>.

namespace NotepadDark10.Core.Text;

/// <summary>
/// The pieces of a text in order, as an immutable B-tree of up to 32 children a node, each node
/// caching its summary once it is known. A change returns a new tree that shares every node it
/// did not touch, so a tree is a snapshot any thread may read. Positions are offsets into the
/// pieces laid end to end. <c>docs/design/text-model.md</c> says how it splits, joins and looks up.
/// </summary>
public sealed class PieceTree
{
    /// <summary>The most children, or pieces, of a node.</summary>
    internal const int MaxChildren = 32;

    /// <summary>The root; null for an empty text.</summary>
    private readonly Node? root;

    /// <summary>Makes a tree over a root.</summary>
    /// <param name="sources">The sources its pieces read from.</param>
    /// <param name="root">The root, or null.</param>
    private PieceTree(TextSources sources, Node? root)
    {
        Sources = sources;
        this.root = root;
    }

    /// <summary>The sources the pieces read from.</summary>
    public TextSources Sources { get; }

    /// <summary>The positions of the text.</summary>
    public long Length => root?.Length ?? 0;

    /// <summary>The summary of the whole text; its counts are -1 while the scan has not passed every piece.</summary>
    public Summary Summary => root?.GetSummary(Sources) ?? Summary.Empty;

    /// <summary>The levels of the tree: 0 for an empty text, 1 for one leaf.</summary>
    internal int Height => root is null ? 0 : root.Height + 1;

    /// <summary>The pieces of the text.</summary>
    internal int PieceCount => Nodes().Sum(n => n is Leaf leaf ? leaf.Pieces.Length : 0);

    /// <summary>The nodes of the tree.</summary>
    internal int NodeCount => Nodes().Count();

    /// <summary>A tree of the given pieces, built in one pass; contiguous pieces become one.</summary>
    /// <param name="sources">The sources the pieces read from.</param>
    /// <param name="pieces">The pieces in order, none empty.</param>
    /// <returns>The tree.</returns>
    public static PieceTree FromPieces(TextSources sources, IReadOnlyList<Piece> pieces) => new(sources, Build(pieces));

    /// <summary>
    /// The tree with a range replaced by pieces. Neither end of the range may fall between a CR
    /// and the LF after it, nor inside a character.
    /// </summary>
    /// <param name="offset">The range's start.</param>
    /// <param name="removeLength">The range's positions; 0 to insert.</param>
    /// <param name="pieces">The pieces put in its place, none empty.</param>
    /// <returns>The new tree; this one is unchanged.</returns>
    public PieceTree Replace(long offset, long removeLength, IReadOnlyList<Piece> pieces)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(offset);
        ArgumentOutOfRangeException.ThrowIfNegative(removeLength);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(offset + removeLength, Length);
        (Node? left, Node? rest) = Split(root, offset);
        (_, Node? right) = Split(rest, removeLength);
        return new PieceTree(Sources, Concat(Concat(left, Build(pieces)), right));
    }

    /// <summary>The tree with a range replaced by another tree's pieces, in a time that grows with the trees' heights alone.</summary>
    /// <param name="offset">The range's start.</param>
    /// <param name="removeLength">The range's positions; 0 to insert.</param>
    /// <param name="inserted">The tree put in its place, over the same sources.</param>
    /// <returns>The new tree; this one is unchanged.</returns>
    public PieceTree Replace(long offset, long removeLength, PieceTree inserted)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(offset);
        ArgumentOutOfRangeException.ThrowIfNegative(removeLength);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(offset + removeLength, Length);
        (Node? left, Node? rest) = Split(root, offset);
        (_, Node? right) = Split(rest, removeLength);
        return new PieceTree(Sources, Concat(Concat(left, inserted.root), right));
    }

    /// <summary>The pieces of a range as a tree of their own, sharing this one's nodes.</summary>
    /// <param name="from">The range's start.</param>
    /// <param name="to">The range's end.</param>
    /// <returns>The range's tree.</returns>
    public PieceTree Slice(long from, long to)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(from);
        ArgumentOutOfRangeException.ThrowIfLessThan(to, from);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(to, Length);
        (_, Node? rest) = Split(root, from);
        (Node? middle, _) = Split(rest, to - from);
        return new PieceTree(Sources, middle);
    }

    /// <summary>The summary of a range, standing alone.</summary>
    /// <param name="from">The range's start.</param>
    /// <param name="to">The range's end.</param>
    /// <returns>Its summary; the counts are -1 where the scan has not passed it.</returns>
    public Summary Summarize(long from, long to)
    {
        from = Math.Max(0, from);
        to = Math.Min(Length, to);
        return root is null || from >= to ? Summary.Empty : Sum(root, 0, from, to);
    }

    /// <summary>The pieces from the one that holds a position to the end, each with its start in the text.</summary>
    /// <param name="offset">The position; the piece that starts there, when one does.</param>
    /// <returns>The pieces in order.</returns>
    public IEnumerable<(Piece Piece, long Start)> PiecesFrom(long offset) =>
        root is null ? [] : From(root, 0, offset);

    /// <summary>The pieces that start before a position, from the nearest back to the first, each with its start.</summary>
    /// <param name="offset">The position.</param>
    /// <returns>The pieces in reverse order.</returns>
    public IEnumerable<(Piece Piece, long Start)> PiecesBefore(long offset) =>
        root is null ? [] : Back(root, 0, offset);

    /// <summary>Finds where the <paramref name="breaks"/>th line break of the text ends.</summary>
    /// <param name="breaks">Which break, from 1.</param>
    /// <param name="position">After its CR, or after its LF when the LF is in the same piece.</param>
    /// <returns>1 when found; 0 when the text has fewer; -1 when the scan has not reached it.</returns>
    internal int FindLineBreak(long breaks, out long position)
    {
        position = 0;
        long remaining = breaks;
        bool crBefore = false;
        return root is null ? 0 : FindBreak(root, 0, ref remaining, ref crBefore, out position);
    }

    /// <summary>Finds the position where a number of UTF-16 code units from the start have passed.</summary>
    /// <param name="units">The code units.</param>
    /// <param name="position">The position; before a surrogate pair the count ends inside.</param>
    /// <returns>1 when found; 0 when the text is shorter; -1 when the scan has not reached it.</returns>
    internal int FindUtf16(long units, out long position)
    {
        position = 0;
        long remaining = units;
        return root is null ? (units == 0 ? 1 : 0) : FindUnits(root, 0, ref remaining, out position);
    }

    /// <summary>How many nodes of this tree are nodes of another, the same objects.</summary>
    /// <param name="other">The other tree.</param>
    /// <returns>The nodes shared.</returns>
    internal int SharedNodeCount(PieceTree other)
    {
        HashSet<Node> theirs = new(other.Nodes(), ReferenceEqualityComparer.Instance);
        return Nodes().Count(theirs.Contains);
    }

    /// <summary>Every node, the root first.</summary>
    /// <returns>The nodes.</returns>
    private IEnumerable<Node> Nodes()
    {
        Stack<Node> stack = new();
        if (root is not null)
        {
            stack.Push(root);
        }

        while (stack.Count > 0)
        {
            Node node = stack.Pop();
            yield return node;
            if (node is Inner inner)
            {
                foreach (Node child in inner.Children)
                {
                    stack.Push(child);
                }
            }
        }
    }

    /// <summary>The summary of a piece, from its source's index.</summary>
    /// <param name="sources">The sources.</param>
    /// <param name="piece">The piece.</param>
    /// <returns>Its summary, the counts -1 while not known.</returns>
    private static Summary PieceSummary(TextSources sources, in Piece piece)
    {
        sources.Get(piece.Source).Index.TrySummarize(piece.Start, piece.Length, out Summary summary);
        return summary;
    }

    /// <summary>The summary of the part of a node inside a range.</summary>
    /// <param name="node">The node.</param>
    /// <param name="start">The node's first position in the text.</param>
    /// <param name="from">The range's start.</param>
    /// <param name="to">The range's end.</param>
    /// <returns>The summary.</returns>
    private Summary Sum(Node node, long start, long from, long to)
    {
        if (from <= start && start + node.Length <= to)
        {
            return node.GetSummary(Sources);
        }

        Summary sum = Summary.Empty;
        long at = start;
        if (node is Leaf leaf)
        {
            foreach (Piece p in leaf.Pieces)
            {
                long a = Math.Max(from, at);
                long b = Math.Min(to, at + p.Length);
                if (a < b)
                {
                    Piece part = new(p.Source, p.Start + (a - at), b - a);
                    sum = Summary.Join(sum, PieceSummary(Sources, part));
                }

                at += p.Length;
            }

            return sum;
        }

        foreach (Node child in ((Inner)node).Children)
        {
            if (at < to && at + child.Length > from)
            {
                sum = Summary.Join(sum, Sum(child, at, from, to));
            }

            at += child.Length;
        }

        return sum;
    }

    /// <summary>The pieces of a node that end after a position.</summary>
    /// <param name="node">The node.</param>
    /// <param name="start">The node's first position.</param>
    /// <param name="offset">The position.</param>
    /// <returns>The pieces in order, with their starts.</returns>
    private static IEnumerable<(Piece, long)> From(Node node, long start, long offset)
    {
        long at = start;
        if (node is Leaf leaf)
        {
            foreach (Piece p in leaf.Pieces)
            {
                if (at + p.Length > offset)
                {
                    yield return (p, at);
                }

                at += p.Length;
            }

            yield break;
        }

        foreach (Node child in ((Inner)node).Children)
        {
            if (at + child.Length > offset)
            {
                foreach ((Piece, long) item in From(child, at, offset))
                {
                    yield return item;
                }
            }

            at += child.Length;
        }
    }

    /// <summary>The pieces of a node that start before a position, nearest first.</summary>
    /// <param name="node">The node.</param>
    /// <param name="start">The node's first position.</param>
    /// <param name="offset">The position.</param>
    /// <returns>The pieces in reverse order, with their starts.</returns>
    private static IEnumerable<(Piece, long)> Back(Node node, long start, long offset)
    {
        if (node is Leaf leaf)
        {
            long end = start + leaf.Length;
            for (int i = leaf.Pieces.Length - 1; i >= 0; i--)
            {
                long at = end - leaf.Pieces[i].Length;
                if (at < offset)
                {
                    yield return (leaf.Pieces[i], at);
                }

                end = at;
            }

            yield break;
        }

        Node[] children = ((Inner)node).Children;
        long childEnd = start + node.Length;
        for (int i = children.Length - 1; i >= 0; i--)
        {
            long at = childEnd - children[i].Length;
            if (at < offset)
            {
                foreach ((Piece, long) item in Back(children[i], at, offset))
                {
                    yield return item;
                }
            }

            childEnd = at;
        }
    }

    /// <summary>Looks for the <paramref name="remaining"/>th line break in a node.</summary>
    /// <param name="node">The node.</param>
    /// <param name="start">Its first position.</param>
    /// <param name="remaining">The breaks still to pass; less those the node holds when it has fewer.</param>
    /// <param name="crBefore">Whether the character before the node is CR; on return, whether the node ends in CR.</param>
    /// <param name="position">Where the break ends, when found.</param>
    /// <returns>1 when found; 0 when the node has fewer; -1 when not known yet.</returns>
    private int FindBreak(Node node, long start, ref long remaining, ref bool crBefore, out long position)
    {
        position = 0;
        long at = start;
        if (node is Leaf leaf)
        {
            foreach (Piece p in leaf.Pieces)
            {
                SourceIndex index = Sources.Get(p.Source).Index;
                int r = index.FindLineBreak(p.Start, p.Length, remaining, crBefore, out long found, out long fewer);
                if (r != 0)
                {
                    position = at + (found - p.Start);
                    return r;
                }

                remaining -= fewer;
                Summary ps = PieceSummary(Sources, p);
                crBefore = ps.IsWithoutUnits ? crBefore : ps.EndsWithCR;
                at += p.Length;
            }

            return 0;
        }

        foreach (Node child in ((Inner)node).Children)
        {
            Summary s = child.GetSummary(Sources);
            if (s.LineBreaks >= 0)
            {
                long holds = s.LineBreaks - (crBefore && s.StartsWithLF ? 1 : 0);
                if (holds < remaining)
                {
                    remaining -= holds;
                    crBefore = s.IsWithoutUnits ? crBefore : s.EndsWithCR;
                    at += child.Length;
                    continue;
                }
            }

            int r = FindBreak(child, at, ref remaining, ref crBefore, out position);
            if (r != 0)
            {
                return r;
            }

            at += child.Length;
        }

        return 0;
    }

    /// <summary>Looks for the position where <paramref name="remaining"/> UTF-16 code units have passed in a node.</summary>
    /// <param name="node">The node.</param>
    /// <param name="start">Its first position.</param>
    /// <param name="remaining">The code units still to pass.</param>
    /// <param name="position">The position, when found.</param>
    /// <returns>1 when found; 0 when the node is shorter; -1 when not known yet.</returns>
    private int FindUnits(Node node, long start, ref long remaining, out long position)
    {
        position = start;
        if (remaining == 0)
        {
            return 1;
        }

        long at = start;
        if (node is Leaf leaf)
        {
            foreach (Piece p in leaf.Pieces)
            {
                SourceIndex index = Sources.Get(p.Source).Index;
                int r = index.FindUtf16(p.Start, p.Length, remaining, out long found);
                if (r != 0)
                {
                    position = at + (found - p.Start);
                    return r;
                }

                remaining -= PieceSummary(Sources, p).Utf16Length;
                at += p.Length;
            }

            position = at;
            return 0;
        }

        foreach (Node child in ((Inner)node).Children)
        {
            Summary s = child.GetSummary(Sources);
            if (s.Utf16Length >= 0 && s.Utf16Length < remaining)
            {
                remaining -= s.Utf16Length;
                at += child.Length;
                continue;
            }

            int r = FindUnits(child, at, ref remaining, out position);
            if (r != 0)
            {
                return r;
            }

            at += child.Length;
        }

        position = at;
        return 0;
    }

    /// <summary>Splits a node at a position into the part before and the part after.</summary>
    /// <param name="node">The node, or null.</param>
    /// <param name="offset">The position, relative to the node.</param>
    /// <returns>The two parts, each null when empty, their roots collapsed.</returns>
    private static (Node? Left, Node? Right) Split(Node? node, long offset)
    {
        if (node is null)
        {
            return (null, null);
        }

        if (offset <= 0)
        {
            return (null, node);
        }

        if (offset >= node.Length)
        {
            return (node, null);
        }

        (Node? left, Node? right) = SplitInside(node, offset);
        return (Collapse(left), Collapse(right));
    }

    /// <summary>Splits a node at a position strictly inside it.</summary>
    /// <param name="node">The node.</param>
    /// <param name="offset">The position, between 1 and the node's length less 1.</param>
    /// <returns>The two parts, each of the node's height.</returns>
    private static (Node? Left, Node? Right) SplitInside(Node node, long offset)
    {
        long at = 0;
        if (node is Leaf leaf)
        {
            Piece[] pieces = leaf.Pieces;
            for (int i = 0; i < pieces.Length; i++)
            {
                Piece p = pieces[i];
                if (offset == at)
                {
                    return (new Leaf(pieces[..i]), new Leaf(pieces[i..]));
                }

                if (offset < at + p.Length)
                {
                    long k = offset - at;
                    Piece head = new(p.Source, p.Start, k);
                    Piece tail = new(p.Source, p.Start + k, p.Length - k);
                    return (new Leaf([.. pieces[..i], head]), new Leaf([tail, .. pieces[(i + 1)..]]));
                }

                at += p.Length;
            }

            throw new InvalidOperationException("The offset is past the leaf.");
        }

        Node[] children = ((Inner)node).Children;
        for (int i = 0; i < children.Length; i++)
        {
            Node child = children[i];
            if (offset == at)
            {
                return (new Inner(children[..i]), new Inner(children[i..]));
            }

            if (offset < at + child.Length)
            {
                (Node? l, Node? r) = SplitInside(child, offset - at);
                Node[] left = l is null ? children[..i] : [.. children[..i], l];
                Node[] right = r is null ? children[(i + 1)..] : [r, .. children[(i + 1)..]];
                return (left.Length == 0 ? null : new Inner(left), right.Length == 0 ? null : new Inner(right));
            }

            at += child.Length;
        }

        throw new InvalidOperationException("The offset is past the node.");
    }

    /// <summary>A root with one child gives way to the child, as many times as it takes.</summary>
    /// <param name="node">The root, or null.</param>
    /// <returns>The collapsed root.</returns>
    private static Node? Collapse(Node? node)
    {
        while (node is Inner { Children.Length: 1 } inner)
        {
            node = inner.Children[0];
        }

        return node;
    }

    /// <summary>The two trees laid end to end.</summary>
    /// <param name="left">The first, or null.</param>
    /// <param name="right">The second, or null.</param>
    /// <returns>The root of the joined tree.</returns>
    private static Node? Concat(Node? left, Node? right)
    {
        if (left is null)
        {
            return right;
        }

        if (right is null)
        {
            return left;
        }

        Node[] joined = Join(left, right);
        return Collapse(joined.Length == 1 ? joined[0] : new Inner(joined));
    }

    /// <summary>Joins two trees into one or two nodes of the taller one's height, merging the nodes along the seam.</summary>
    /// <param name="left">The first.</param>
    /// <param name="right">The second.</param>
    /// <returns>One node, or two when one would hold too many.</returns>
    private static Node[] Join(Node left, Node right)
    {
        if (left.Height == right.Height)
        {
            return MergeSame(left, right);
        }

        if (left.Height > right.Height)
        {
            Node[] children = ((Inner)left).Children;
            Node[] seam = Join(children[^1], right);
            return MakeInners([.. children[..^1], .. seam]);
        }

        Node[] rightChildren = ((Inner)right).Children;
        Node[] rightSeam = Join(left, rightChildren[0]);
        return MakeInners([.. rightSeam, .. rightChildren[1..]]);
    }

    /// <summary>Merges two nodes of one height, and their seam all the way down.</summary>
    /// <param name="left">The first.</param>
    /// <param name="right">The second.</param>
    /// <returns>One node, or two of about half each.</returns>
    private static Node[] MergeSame(Node left, Node right)
    {
        if (left is Leaf a && right is Leaf b)
        {
            Piece[] pieces;
            if (a.Pieces[^1].IsContinuedBy(b.Pieces[0]))
            {
                Piece joined = a.Pieces[^1] with { Length = a.Pieces[^1].Length + b.Pieces[0].Length };
                pieces = [.. a.Pieces[..^1], joined, .. b.Pieces[1..]];
            }
            else
            {
                pieces = [.. a.Pieces, .. b.Pieces];
            }

            return pieces.Length <= MaxChildren
                ? [new Leaf(pieces)]
                : [new Leaf(pieces[..(pieces.Length / 2)]), new Leaf(pieces[(pieces.Length / 2)..])];
        }

        Node[] l = ((Inner)left).Children;
        Node[] r = ((Inner)right).Children;
        return MakeInners([.. l[..^1], .. MergeSame(l[^1], r[0]), .. r[1..]]);
    }

    /// <summary>One inner node of the children, or two when they are too many.</summary>
    /// <param name="children">At most twice <see cref="MaxChildren"/> children of one height.</param>
    /// <returns>One or two nodes.</returns>
    private static Node[] MakeInners(Node[] children) => children.Length <= MaxChildren
        ? [new Inner(children)]
        : [new Inner(children[..(children.Length / 2)]), new Inner(children[(children.Length / 2)..])];

    /// <summary>A tree of pieces, built level by level, contiguous pieces made one.</summary>
    /// <param name="pieces">The pieces.</param>
    /// <returns>The root, or null for none.</returns>
    private static Node? Build(IReadOnlyList<Piece> pieces)
    {
        List<Piece> merged = new(pieces.Count);
        foreach (Piece p in pieces)
        {
            if (p.Length == 0)
            {
                continue;
            }

            if (merged.Count > 0 && merged[^1].IsContinuedBy(p))
            {
                merged[^1] = merged[^1] with { Length = merged[^1].Length + p.Length };
            }
            else
            {
                merged.Add(p);
            }
        }

        if (merged.Count == 0)
        {
            return null;
        }

        List<Node> level = [.. Chunks(merged).Select(c => new Leaf(c))];
        while (level.Count > 1)
        {
            level = [.. Chunks(level).Select(c => new Inner(c))];
        }

        return level[0];
    }

    /// <summary>Cuts items into runs of at most <see cref="MaxChildren"/>, as even as can be.</summary>
    /// <typeparam name="T">A piece or a node.</typeparam>
    /// <param name="items">The items.</param>
    /// <returns>The runs, in order.</returns>
    private static IEnumerable<T[]> Chunks<T>(List<T> items)
    {
        int count = (items.Count + MaxChildren - 1) / MaxChildren;
        for (int i = 0; i < count; i++)
        {
            int from = (int)((long)items.Count * i / count);
            int to = (int)((long)items.Count * (i + 1) / count);
            yield return [.. items.GetRange(from, to - from)];
        }
    }

    /// <summary>A node of the tree: its length, height and, once known, its summary.</summary>
    /// <param name="length">The positions under it.</param>
    /// <param name="height">0 for a leaf.</param>
    private abstract class Node(long length, int height)
    {
        /// <summary>The summary, boxed, once every count of it is known; written once, read from any thread.</summary>
        private object? known;

        /// <summary>The positions under the node.</summary>
        public long Length { get; } = length;

        /// <summary>The node's height: 0 for a leaf.</summary>
        public int Height { get; } = height;

        /// <summary>The node's summary, cached once known; recomputed while the scan has not passed it.</summary>
        /// <param name="sources">The sources of the pieces.</param>
        /// <returns>The summary.</returns>
        public Summary GetSummary(TextSources sources)
        {
            if (Volatile.Read(ref known) is Summary cached)
            {
                return cached;
            }

            Summary computed = Compute(sources);
            if (computed.IsKnown)
            {
                Volatile.Write(ref known, computed);
            }

            return computed;
        }

        /// <summary>Joins the summaries of what is under the node.</summary>
        /// <param name="sources">The sources of the pieces.</param>
        /// <returns>The summary.</returns>
        protected abstract Summary Compute(TextSources sources);
    }

    /// <summary>A node of pieces.</summary>
    /// <param name="pieces">The pieces, in order, none empty; the leaf keeps the array.</param>
    private sealed class Leaf(Piece[] pieces) : Node(pieces.Sum(p => p.Length), 0)
    {
        /// <summary>The pieces, in order, none empty.</summary>
        public Piece[] Pieces { get; } = pieces;

        /// <inheritdoc/>
        protected override Summary Compute(TextSources sources)
        {
            Summary sum = Summary.Empty;
            foreach (Piece p in Pieces)
            {
                sum = Summary.Join(sum, PieceSummary(sources, p));
            }

            return sum;
        }
    }

    /// <summary>A node of nodes of one height.</summary>
    /// <param name="children">The children, in order, at least one, all of one height; the node keeps the array.</param>
    private sealed class Inner(Node[] children) : Node(children.Sum(c => c.Length), children[0].Height + 1)
    {
        /// <summary>The children, in order.</summary>
        public Node[] Children { get; } = children;

        /// <inheritdoc/>
        protected override Summary Compute(TextSources sources)
        {
            Summary sum = Summary.Empty;
            foreach (Node child in Children)
            {
                sum = Summary.Join(sum, child.GetSummary(sources));
            }

            return sum;
        }
    }
}
