using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;
using Vintagestory.ServerMods;
using Vintagestory.ServerMods.NoObf;

namespace RealisticTreeHeights;

/// <summary>
/// Base for the mod's own tree generators: trees the game's TreeGen can't grow in the real species' form,
/// so the mod builds them geometrically instead. A subclass returns the tree as block offsets and kinds
/// (<see cref="Shape"/>); this class places them like the game's TreeGen does: only into air, replaceable
/// blocks or (for logs) leaves, marking the forest floor outline as it goes, then grows the forest floor
/// through the game's internal <c>ForestFloorSystem</c> by reflection.
/// </summary>
public abstract class OwnTreeGenerator : ITreeGenerator
{
    /// <summary>Block kinds a shape returns.</summary>
    protected const int Log = 1, Leaf = 2, Branchy = 3;

    protected readonly TreeGenConfig config;
    private readonly ForestFloorSystem forestFloor;
    /// <summary>Height relative to the mod's default for this tree (from the config's height factor and GlobalMultiplier).</summary>
    protected readonly float heightScale;
    /// <summary>Crown width relative to the mod's default for this tree (from the config's crown factor).</summary>
    protected readonly float crownScale;
    protected readonly int logId, leavesId, branchyId;

    private static readonly FieldInfo forestFloorField = AccessTools.Field(typeof(TreeGen), "forestFloor");
    private static readonly MethodInfo clearOutline = AccessTools.Method(typeof(ForestFloorSystem), "ClearOutline");
    private static readonly MethodInfo getOutline = AccessTools.Method(typeof(ForestFloorSystem), "GetOutline");
    private static readonly MethodInfo createForestFloor = AccessTools.Method(typeof(ForestFloorSystem), "CreateForestFloor");

    protected OwnTreeGenerator(TreeGenConfig config, ForestFloorSystem forestFloor, float heightScale, float crownScale, int logId, int leavesId, int branchyId)
    {
        this.config = config;
        this.forestFloor = forestFloor;
        this.heightScale = heightScale;
        this.crownScale = crownScale;
        this.logId = logId;
        this.leavesId = leavesId;
        this.branchyId = branchyId;
    }

    /// <summary>The game's forest floor system of a TreeGen, or null.</summary>
    protected static ForestFloorSystem ForestFloorOf(ITreeGenerator gen) => forestFloorField?.GetValue(gen) as ForestFloorSystem;

    /// <summary>Block offsets from the base (y 0 = first block above the ground) and their kind.</summary>
    internal abstract Dictionary<(int x, int y, int z), int> Shape(float size, IRandom rand);

    /// <summary>The block id for each placed block. Override to vary leaves by position.</summary>
    protected virtual System.Func<(int x, int y, int z), int, int> BlockIds(Dictionary<(int x, int y, int z), int> blocks)
        => (_, kind) => kind == Log ? logId : kind == Branchy ? branchyId : leavesId;

    public void GrowTree(IBlockAccessor ba, BlockPos pos, TreeGenParams treeGenParams, IRandom rand)
    {
        float size = treeGenParams.size * config.sizeMultiplier + config.sizeVar.nextFloat(1f, rand);
        var blocks = Shape(size, rand);
        var ids = BlockIds(blocks);

        bool floor = forestFloor != null && !treeGenParams.skipForestFloor && clearOutline != null && getOutline != null && createForestFloor != null;
        short[] outline = null;
        if (floor)
        {
            clearOutline.Invoke(forestFloor, null);
            outline = getOutline.Invoke(forestFloor, null) as short[];
        }

        var p = new BlockPos(pos.dimension);
        foreach (var kv in blocks)
        {
            var (x, y, z) = kv.Key;
            p.Set(pos.X + x, pos.Y + 1 + y, pos.Z + z);
            if (p.Y <= 0 || p.Y >= ba.MapSizeY) continue;
            if (!CanPlace(ba, p, kv.Value == Log)) continue;
            ba.SetBlock(ids(kv.Key, kv.Value), p);
            if (outline != null) MarkOutline(outline, x, z);
        }

        if (floor) createForestFloor.Invoke(forestFloor, new object[] { ba, config, pos, rand, treeGenParams.treesInChunkGenerated });
    }

    /// <summary>Air, plants and other replaceable blocks, and leaves (logs may replace those too).</summary>
    private static bool CanPlace(IBlockAccessor ba, BlockPos p, bool log)
    {
        int id = ba.GetBlockId(p);
        if (id == 0) return true;
        if (id < 0) return false;
        var b = ba.GetBlock(id);
        if (b == null) return false;
        if (b.Replaceable >= 6000) return true;
        return log && b.BlockMaterial == EnumBlockMaterial.Leaves;
    }

    // Same footprint the game's TreeGen marks, so the forest floor (litter, ferns) follows the crown.
    private static void MarkOutline(short[] o, int dx, int dz)
    {
        int zi = dz + 16, xi = dx + 16;
        if (zi <= 1 || zi >= 31 || xi <= 1 || xi >= 31) return;
        int i = zi * 33 + xi;
        o[i - 68]++; o[i - 67]++; o[i - 66]++; o[i - 65]++; o[i - 64]++;
        o[i - 35]++; o[i - 34] += 2; o[i - 33] += 2; o[i - 32] += 2; o[i - 31]++;
        o[i - 2]++; o[i - 1] += 2; o[i] += 3; o[i + 1] += 2; o[i + 2]++;
        o[i + 33]++;
    }

    /// <summary>Collects blocks for a shape: logs win over leaves, branchy leaves over plain leaves.</summary>
    protected sealed class Voxels
    {
        public readonly Dictionary<(int x, int y, int z), int> Blocks = new();

        public void Put(double x, double y, double z, int kind)
        {
            var k = ((int)Math.Floor(x), (int)Math.Floor(y), (int)Math.Floor(z));
            if (k.Item2 < 0) return;
            if (!Blocks.TryGetValue(k, out int old) || Rank(kind) > Rank(old)) Blocks[k] = kind;
        }

        public void Put(Vec3d p, int kind) => Put(p.X, p.Y, p.Z, kind);

        private static int Rank(int kind) => kind == Log ? 2 : kind == Branchy ? 1 : 0;

        /// <summary>A line of blocks; the default step leaves no gaps, also none between diagonal neighbours.</summary>
        public void Line(Vec3d a, Vec3d b, int kind, double step = 0.3)
        {
            double d = a.DistanceTo(b);
            int k = Math.Max(1, (int)(d / step));
            for (int j = 0; j <= k; j++)
            {
                double t = (double)j / k;
                Put(a.X + (b.X - a.X) * t, a.Y + (b.Y - a.Y) * t, a.Z + (b.Z - a.Z) * t, kind);
            }
        }
    }
}
