using System;
using System.Collections.Generic;
using Vintagestory.API.MathTools;

namespace RealisticTreeHeights;

/// <summary>
/// Turns the paths of a tree's limbs into slim branch blocks (<see cref="BlockTreeBranch"/>). Every block is joined to
/// the one before it, corner to corner where the path is diagonal, back to the trunk. Where paths meet they share a
/// block, and a branch is never thicker than the one it grows from.
/// </summary>
internal sealed class SlimLimbs
{
    private sealed class Piece
    {
        public Vec3i Cell;
        public Piece Parent;
        public int Size; // index in BlockTreeBranch.Sizes; higher is thinner
        public bool Trunk;
    }

    private readonly Dictionary<(int x, int y, int z), Piece> pieces = new();
    private readonly List<Piece> grown = new(); // branch pieces in the order they were added, so the result doesn't depend on hashing
    private readonly float scale;

    /// <param name="scale">Thickness relative to a full-grown tree's.</param>
    public SlimLimbs(float scale) => this.scale = scale;

    private static (int, int, int) Key(Vec3i c) => (c.X, c.Y, c.Z);
    private static Vec3i CellOf(double x, double y, double z) => new((int)Math.Floor(x), (int)Math.Floor(y), (int)Math.Floor(z));

    public void AddTrunk(IEnumerable<(int x, int y, int z)> cells)
    {
        foreach (var c in cells) pieces[c] = new Piece { Cell = new Vec3i(c.x, c.y, c.z), Trunk = true };
    }

    /// <summary>Adds a limb whose thickness follows from its length: 6/16 to 12/16 where it starts, 4/16 or 6/16 at the tip.</summary>
    public void Add(List<Vec3d> path)
    {
        double length = 0;
        for (int i = 1; i < path.Count; i++) length += path[i].DistanceTo(path[i - 1]);
        Add(path, GameMath.Clamp((int)(4 + length * 0.75), 6, 12), length >= 6 ? 6 : 4);
    }

    /// <summary>Adds a limb along a path that starts in the trunk or at an earlier limb.</summary>
    /// <param name="thick">Size at the start, in sixteenths of a block.</param>
    /// <param name="thin">Size at the tip.</param>
    public void Add(List<Vec3d> path, int thick, int thin)
    {
        var cells = new List<Vec3i>();
        void Walk(Vec3d a, Vec3d b)
        {
            int n = Math.Max(1, (int)Math.Ceiling(a.DistanceTo(b) / 0.1));
            for (int i = 0; i <= n; i++)
            {
                double t = (double)i / n;
                var c = CellOf(a.X + (b.X - a.X) * t, a.Y + (b.Y - a.Y) * t, a.Z + (b.Z - a.Z) * t);
                if (c.Y >= 0 && (cells.Count == 0 || !cells[^1].Equals(c))) cells.Add(c);
            }
        }

        // Shortcuts across corners can leave an earlier limb's path beside its blocks: start from the nearest block.
        var first = path[0];
        if (!pieces.ContainsKey(Key(CellOf(first.X, first.Y, first.Z))))
        {
            var near = Nearest(first);
            if (near == null) return;
            Walk(new Vec3d(near.Cell.X + 0.5, near.Cell.Y + 0.5, near.Cell.Z + 0.5), first);
        }
        for (int i = 0; i + 1 < path.Count; i++) Walk(path[i], path[i + 1]);
        if (cells.Count == 0) return;

        // Cut corners: go on to the furthest cell that still touches this one.
        var chain = new List<Vec3i> { cells[0] };
        for (int i = 0; i < cells.Count - 1;)
        {
            int j = i + 1;
            while (j + 1 < cells.Count && Touch(cells[i], cells[j + 1])) j++;
            chain.Add(cells[j]);
            i = j;
        }

        Piece prev = null;
        for (int i = 0; i < chain.Count; i++)
        {
            if (!pieces.TryGetValue(Key(chain[i]), out var piece))
            {
                if (prev == null) return;
                int size = SizeIndex((thick + (thin - thick) * (float)i / Math.Max(1, chain.Count - 1)) * scale);
                piece = new Piece { Cell = chain[i], Parent = prev, Size = prev.Trunk ? size : Math.Max(size, prev.Size) };
                pieces[Key(chain[i])] = piece;
                grown.Add(piece);
            }
            prev = piece;
        }
    }

    /// <summary>Writes the branches into a tree's blocks, over leaves; kinds are first + the index in <see cref="BlockTreeBranch.Ids"/>.</summary>
    public bool Has((int x, int y, int z) cell) => pieces.ContainsKey(cell);

    /// <summary>
    /// Places the branches from the trunk outwards. One that can't be placed (the tree grows against a cliff or another
    /// tree) takes everything that grows from it away, so nothing hangs in the air.
    /// </summary>
    /// <param name="place">Gets the block's cell and its index in <see cref="BlockTreeBranch.Ids"/>; false if there is no room.</param>
    public void Place(System.Func<(int x, int y, int z), int, bool> place)
    {
        var lost = new HashSet<Piece>();
        foreach (var p in grown)
            if (lost.Contains(p.Parent) || !place(Key(p.Cell), Index(p))) lost.Add(p);
    }

    private static int Index(Piece p) =>
        p.Size * BlockTreeBranch.Directions.Length + BlockTreeBranch.DirectionOf(p.Parent.Cell.X - p.Cell.X, p.Parent.Cell.Y - p.Cell.Y, p.Parent.Cell.Z - p.Cell.Z);

    public void PutInto(Dictionary<(int x, int y, int z), int> blocks, int first)
    {
        foreach (var p in grown) blocks[Key(p.Cell)] = first + Index(p);
    }

    private Piece Nearest(Vec3d p)
    {
        Piece near = null;
        double best = double.MaxValue;
        // Usually it is right beside the path.
        var c = CellOf(p.X, p.Y, p.Z);
        for (int x = -1; x <= 1; x++)
            for (int y = -1; y <= 1; y++)
                for (int z = -1; z <= 1; z++)
                {
                    if (!pieces.TryGetValue((c.X + x, c.Y + y, c.Z + z), out var beside)) continue;
                    double d = p.SquareDistanceTo(beside.Cell.X + 0.5, beside.Cell.Y + 0.5, beside.Cell.Z + 0.5);
                    if (d < best) { best = d; near = beside; }
                }
        if (near != null) return near;
        foreach (var g in grown)
        {
            double d = p.SquareDistanceTo(g.Cell.X + 0.5, g.Cell.Y + 0.5, g.Cell.Z + 0.5);
            if (d < best) { best = d; near = g; }
        }
        return near;
    }

    private static bool Touch(Vec3i a, Vec3i b) => Math.Abs(a.X - b.X) <= 1 && Math.Abs(a.Y - b.Y) <= 1 && Math.Abs(a.Z - b.Z) <= 1;

    private static int SizeIndex(float size)
    {
        int best = 0;
        for (int i = 1; i < BlockTreeBranch.Sizes.Length; i++)
            if (Math.Abs(BlockTreeBranch.Sizes[i] - size) < Math.Abs(BlockTreeBranch.Sizes[best] - size)) best = i;
        return best;
    }
}
