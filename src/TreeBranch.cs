using System;
using System.Collections.Generic;
using Vintagestory.API.Common;
using Vintagestory.API.Datastructures;
using Vintagestory.API.MathTools;

namespace RealisticTreeHeights;

/// <summary>Registers the branch block's class. Runs on the client too, which draws it and moves the player.</summary>
public class TreeBranchModSystem : ModSystem
{
    public override void Start(ICoreAPI api) => api.RegisterBlockClass("RealisticTreeHeights.TreeBranch", typeof(BlockTreeBranch));
}

/// <summary>
/// A slim branch: a straight piece of wood from the middle of this block to the middle of the block it grows from,
/// which can be any of the 26 neighbours. The blocks and shapes come from tools/gen_branches.py.
/// What is solid follows the wood: small boxes along this piece, and along the near half of each branch that grows from
/// here. The game only asks a block about the space inside it, so each block covers its own part of a diagonal piece.
/// </summary>
public class BlockTreeBranch : Block
{
    /// <summary>Thickness in sixteenths of a block, thickest first.</summary>
    public static readonly int[] Sizes = { 12, 10, 8, 6, 4 };

    /// <summary>The 26 directions to a parent, in the order generators number them, with their names in the block code.</summary>
    public static readonly (int x, int y, int z, string code)[] Directions = MakeDirections();

    private int size;
    private int parent = -1;

    // Boxes by thickness and by what is joined to the block: few combinations really occur, and they never change.
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<UInt128, (Cuboidf[] solid, Cuboidf[] outline)> boxes = new();

    private static (int, int, int, string)[] MakeDirections()
    {
        var all = new List<(int, int, int, string)>();
        for (int y = -1; y <= 1; y++)
            for (int z = -1; z <= 1; z++)
                for (int x = -1; x <= 1; x++)
                    if (x != 0 || y != 0 || z != 0)
                        all.Add((x, y, z, (y > 0 ? "u" : y < 0 ? "d" : "") + (z < 0 ? "n" : z > 0 ? "s" : "") + (x > 0 ? "e" : x < 0 ? "w" : "")));
        return all.ToArray();
    }

    /// <summary>The number of the direction (x, y, z), each -1, 0 or 1.</summary>
    public static int DirectionOf(int x, int y, int z)
    {
        int i = (y + 1) * 9 + (z + 1) * 3 + x + 1;
        return i > 13 ? i - 1 : i;
    }

    /// <summary>
    /// The block ids of a wood's branches, by size index x 26 + direction. Null if any is missing.
    /// </summary>
    public static int[] Ids(System.Func<AssetLocation, Block> getBlock, string wood)
    {
        var ids = new int[Sizes.Length * Directions.Length];
        for (int s = 0; s < Sizes.Length; s++)
            for (int d = 0; d < Directions.Length; d++)
            {
                var block = getBlock(new AssetLocation("realistictreeheights", $"treebranch-{wood}-{Sizes[s]}-{Directions[d].code}"));
                if (block == null || block.Id == 0) return null;
                ids[s * Directions.Length + d] = block.Id;
            }
        return ids;
    }

    public override void OnLoaded(ICoreAPI api)
    {
        base.OnLoaded(api);
        ReadVariant();
    }

    internal void ReadVariant()
    {
        var parts = Code.Path.Split('-'); // treebranch-oak-12-une
        size = int.Parse(parts[^2]);
        parent = Array.FindIndex(Directions, d => d.code == parts[^1]);
    }

    public int Thickness => size;
    /// <summary>The direction this branch grows from, as an index in <see cref="Directions"/>.</summary>
    public int Parent => parent;

    public override Cuboidf[] GetCollisionBoxes(IBlockAccessor blockAccessor, BlockPos pos) => BoxesAt(blockAccessor, pos).solid;

    public override Cuboidf[] GetSelectionBoxes(IBlockAccessor blockAccessor, BlockPos pos) => BoxesAt(blockAccessor, pos).outline;

    private (Cuboidf[] solid, Cuboidf[] outline) BoxesAt(IBlockAccessor ba, BlockPos pos)
    {
        if (parent < 0) return (CollisionBoxes, SelectionBoxes);
        // Three bits per direction: 0 nothing joined there, otherwise 1 + the index of the joined piece's size.
        UInt128 joined = (UInt128)(1 + Array.IndexOf(Sizes, size)) << (parent * 3);
        var p = new BlockPos(pos.dimension);
        for (int d = 0; d < Directions.Length; d++)
        {
            if (d == parent) continue;
            var (x, y, z, _) = Directions[d];
            p.Set(pos.X + x, pos.Y + y, pos.Z + z);
            if (ba.GetBlock(p) is BlockTreeBranch b && b.parent == Directions.Length - 1 - d) joined |= (UInt128)(1 + Array.IndexOf(Sizes, b.size)) << (d * 3);
        }
        return boxes.GetOrAdd(joined, MakeBoxes);
    }

    private static (Cuboidf[] solid, Cuboidf[] outline) MakeBoxes(UInt128 joined)
    {
        var solid = new List<Cuboidf>();
        Cuboidf outline = null;
        for (int d = 0; d < Directions.Length; d++)
        {
            int s = (int)(joined >> (d * 3) & 7);
            if (s == 0) continue;
            var (x, y, z, _) = Directions[d];
            float half = Sizes[s - 1] / 32f;
            // From the middle to the side, edge or corner. A slope is two steps of a quarter block, low enough to walk up.
            float hx = Math.Max(half, x == 0 ? 0 : 0.125f), hz = Math.Max(half, z == 0 ? 0 : 0.125f), hy = x == 0 && z == 0 ? Math.Max(half, 0.125f) : half;
            for (float t = 0.125f; t < 0.5f; t += 0.25f)
            {
                float cx = 0.5f + x * t, cy = 0.5f + y * t, cz = 0.5f + z * t;
                var box = new Cuboidf(Math.Max(0, cx - hx), Math.Max(0, cy - hy), Math.Max(0, cz - hz), Math.Min(1, cx + hx), Math.Min(1, cy + hy), Math.Min(1, cz + hz));
                solid.Add(box);
                outline = outline == null ? box.Clone() : new Cuboidf(Math.Min(outline.X1, box.X1), Math.Min(outline.Y1, box.Y1), Math.Min(outline.Z1, box.Z1), Math.Max(outline.X2, box.X2), Math.Max(outline.Y2, box.Y2), Math.Max(outline.Z2, box.Z2));
            }
        }
        return (solid.ToArray(), new[] { outline });
    }
}
