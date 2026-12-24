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
    /// <summary>Slim branches (<see cref="BlockTreeBranch"/>): this plus the block's index in <see cref="branchIds"/>.</summary>
    internal const int Slim = 100;

    /// <summary>The wood's slim branch blocks (<see cref="BlockTreeBranch.Ids"/>), or null for a tree without them.</summary>
    protected int[] branchIds;
    public bool HasSlimBranches => branchIds != null;

    /// <summary>Grows the tree's limbs as slim branches from now on; null for logs and branchy leaves.</summary>
    public void UseSlimBranches(int[] ids) => branchIds = ids;

    protected readonly TreeGenConfig config;
    private readonly ForestFloorSystem forestFloor;
    /// <summary>Height relative to the mod's default for this tree (from the config's height factor and GlobalMultiplier).</summary>
    protected readonly float heightScale;
    /// <summary>Crown width relative to the mod's default for this tree (from the config's crown factor).</summary>
    protected readonly float crownScale;
    protected readonly int logId, leavesId, branchyId;
    // The seven numbered variants of the leaves and branchy leaves (see NumberedLeaves), looked up on the first tree.
    private (int leaves, int branchy)[] numbered;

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
    internal static ForestFloorSystem ForestFloorOf(ITreeGenerator gen) => forestFloorField?.GetValue(gen) as ForestFloorSystem;

    /// <summary>Whether some logs are the tree's other log block (resin logs in pine), as often as the game places them.</summary>
    protected virtual bool PlacesOtherLogs => false;

    /// <summary>Block offsets from the base (y 0 = first block above the ground) and their kind.</summary>
    internal abstract Dictionary<(int x, int y, int z), int> Shape(float size, IRandom rand);

    /// <summary>The tree for a place in the world; only a tree that adapts to its place (a mangrove in water) needs its own.</summary>
    protected virtual Dictionary<(int x, int y, int z), int> ShapeAt(IBlockAccessor ba, BlockPos pos, float size, IRandom rand) => Shape(size, rand);

    /// <summary>Whether logs may take the place of water plants and other undergrowth.</summary>
    protected virtual bool LogsReplacePlants => false;

    /// <summary>Called when the tree's blocks are placed.</summary>
    protected virtual void AfterPlacing(IBlockAccessor ba, BlockPos pos, Dictionary<(int x, int y, int z), int> blocks, IRandom rand) { }

    /// <summary>
    /// Makes the tree fell in one piece. The axe goes from block to touching block (diagonals count), and never from
    /// leaves back to branchy leaves or from either back to logs. So a log that isn't joined to the trunk by logs
    /// becomes branchy leaves, and branchy leaves not joined to a log by branchy leaves become plain leaves.
    /// </summary>
    internal static void JoinToTrunk(Dictionary<(int x, int y, int z), int> blocks)
    {
        var joined = new HashSet<(int x, int y, int z)>();
        foreach (var kv in blocks) if (kv.Value == Log && kv.Key.y == 0) joined.Add(kv.Key);
        foreach (int kind in new[] { Log, Branchy })
        {
            if (kind == Branchy) foreach (var kv in blocks) if (kv.Value >= Slim) joined.Add(kv.Key); // always joined to the trunk (SlimLimbs)
            var queue = new Queue<(int x, int y, int z)>(joined);
            while (queue.Count > 0)
            {
                var (x, y, z) = queue.Dequeue();
                for (int dx = -1; dx <= 1; dx++)
                    for (int dy = -1; dy <= 1; dy++)
                        for (int dz = -1; dz <= 1; dz++)
                        {
                            var k = (x + dx, y + dy, z + dz);
                            if (blocks.TryGetValue(k, out int found) && found == kind && joined.Add(k)) queue.Enqueue(k);
                        }
            }
            var loose = new List<(int x, int y, int z)>();
            foreach (var kv in blocks) if (kv.Value == kind && !joined.Contains(kv.Key)) loose.Add(kv.Key);
            foreach (var k in loose) blocks[k] = kind == Log ? Branchy : Leaf;
        }
    }

    /// <summary>
    /// The game has seven numbered copies of each grown leaf block ("leaves-grown1-oak" to "leaves-grown7-oak") and
    /// gives each tree one number. The axe fells the leaves with the number it meets most on the logs, and leaves
    /// neighbouring trees alone. Leaves without a number ("leaves-grown-oak") it can't follow: they stay in the air.
    /// Blocks without numbered copies (another mod's leaves) are used as they are.
    /// </summary>
    private (int leaves, int branchy)[] NumberedLeaves(IBlockAccessor ba)
    {
        var found = new List<(int, int)>();
        for (int i = 1; i <= 7; i++)
        {
            int leaves = Numbered(ba, leavesId, i), branchy = Numbered(ba, branchyId, i);
            if (leaves <= 0 || branchy <= 0) break;
            found.Add((leaves, branchy));
        }
        return found.Count > 0 ? found.ToArray() : new[] { (leavesId, branchyId) };
    }

    private static int Numbered(IBlockAccessor ba, int id, int number)
    {
        var code = ba.GetBlock(id)?.Code;
        if (code == null || code.SecondCodePart() != "grown") return 0;
        return ba.GetBlock(new AssetLocation(code.Domain, code.FirstCodePart() + "-grown" + number + "-" + code.CodePartsAfterSecond()))?.Id ?? 0;
    }

    public void GrowTree(IBlockAccessor ba, BlockPos pos, TreeGenParams treeGenParams, IRandom rand)
    {
        float size = treeGenParams.size * config.sizeMultiplier + config.sizeVar.nextFloat(1f, rand);
        var blocks = ShapeAt(ba, pos, size, rand);
        JoinToTrunk(blocks);
        numbered ??= NumberedLeaves(ba);
        var (leaves, branchy) = numbered[rand.NextInt(numbered.Length)];

        short[] outline = StartForestFloor(treeGenParams.skipForestFloor ? null : forestFloor);

        int otherLogId = PlacesOtherLogs ? config.treeBlocks.otherLogBlockId : 0;
        double otherLogChance = otherLogId > 0 ? treeGenParams.otherBlockChance * config.treeBlocks.otherLogChance : 0;

        var p = new BlockPos(pos.dimension);
        var lost = branchIds == null ? null : BranchesWithoutRoom(ba, pos, blocks);
        foreach (var kv in blocks)
        {
            var (x, y, z) = kv.Key;
            p.Set(pos.X + x, pos.Y + 1 + y, pos.Z + z);
            if (p.Y <= 0 || p.Y >= ba.MapSizeY || lost?.Contains(kv.Key) == true) continue;
            if (!CanPlace(ba, p, kv.Value == Log || kv.Value >= Slim)) continue;
            int log = otherLogChance > 0 && kv.Value == Log && rand.NextDouble() < otherLogChance ? otherLogId : logId;
            ba.SetBlock(kv.Value >= Slim ? branchIds[kv.Value - Slim] : kv.Value == Log ? log : kv.Value == Branchy ? branchy : leaves, p);
            if (outline != null) MarkOutline(outline, x, z);
        }

        AfterPlacing(ba, pos, blocks, rand);
        if (outline != null) FinishForestFloor(forestFloor, ba, config, pos, rand, treeGenParams.treesInChunkGenerated);
    }

    /// <summary>Slim branches that have no room, against a cliff or another tree, and all that grows from them: they would hang in the air.</summary>
    private HashSet<(int x, int y, int z)> BranchesWithoutRoom(IBlockAccessor ba, BlockPos pos, Dictionary<(int x, int y, int z), int> blocks)
    {
        var fits = new Dictionary<(int x, int y, int z), bool>();
        var lost = new HashSet<(int x, int y, int z)>();
        var way = new List<(int x, int y, int z)>();
        var p = new BlockPos(pos.dimension);
        foreach (var kv in blocks)
        {
            // Back along the branch to a piece that is already known, or to the trunk.
            way.Clear();
            var at = kv.Key;
            bool ok = true;
            while (blocks.TryGetValue(at, out int kind) && kind >= Slim && !fits.TryGetValue(at, out ok))
            {
                way.Add(at);
                ok = true;
                var d = BlockTreeBranch.Directions[(kind - Slim) % BlockTreeBranch.Directions.Length];
                at = (at.x + d.x, at.y + d.y, at.z + d.z);
            }
            for (int i = way.Count - 1; i >= 0; i--)
            {
                ok = ok && CanPlaceBranch(ba, p.Set(pos.X + way[i].x, pos.Y + 1 + way[i].y, pos.Z + way[i].z));
                fits[way[i]] = ok;
                if (!ok) lost.Add(way[i]);
            }
        }
        return lost;
    }

    /// <summary>Clears the game's record of where a tree's blocks are and returns it; null if there is no forest floor to make.</summary>
    internal static short[] StartForestFloor(ForestFloorSystem floor)
    {
        if (floor == null || clearOutline == null || getOutline == null || createForestFloor == null) return null;
        clearOutline.Invoke(floor, null);
        return getOutline.Invoke(floor, null) as short[];
    }

    internal static void FinishForestFloor(ForestFloorSystem floor, IBlockAccessor ba, TreeGenConfig config, BlockPos pos, IRandom rand, int treesInChunk)
    {
        if (floor != null) createForestFloor.Invoke(floor, new object[] { ba, config, pos, rand, treesInChunk });
    }

    /// <summary>Whether a branch can grow here: air, undergrowth or leaves.</summary>
    internal static bool CanPlaceBranch(IBlockAccessor ba, BlockPos p)
    {
        int id = ba.GetBlockId(p);
        if (id <= 0) return id == 0;
        var b = ba.GetBlock(id);
        return b != null && (b.Replaceable >= 6000 || b.BlockMaterial == EnumBlockMaterial.Leaves);
    }

    /// <summary>Air, plants and other replaceable blocks, and leaves (logs may replace those too).</summary>
    protected bool CanPlace(IBlockAccessor ba, BlockPos p, bool log)
    {
        int id = ba.GetBlockId(p);
        if (id == 0) return true;
        if (id < 0) return false;
        var b = ba.GetBlock(id);
        if (b == null) return false;
        if (b.Replaceable >= 6000) return true;
        return log && (b.BlockMaterial == EnumBlockMaterial.Leaves || LogsReplacePlants && b.BlockMaterial == EnumBlockMaterial.Plant);
    }

    // Same footprint the game's TreeGen marks, so the forest floor (litter, ferns) follows the crown.
    internal static void MarkOutline(short[] o, int dx, int dz)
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
