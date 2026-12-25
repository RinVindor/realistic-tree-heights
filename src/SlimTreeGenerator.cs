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
/// Grows a tree of the game's own generator with slim branches (<see cref="BlockTreeBranch"/>). It takes the same steps
/// as TreeGen.growBranch, with the same config and the same random numbers, so height, crown and the places of the limbs
/// stay what they were. But it keeps the path of every limb, and builds the limbs from branch blocks instead of logs
/// and solid branchy leaves. Trunks stay logs, and the leaves stay where they were.
/// </summary>
public class SlimTreeGenerator : ITreeGenerator
{
    private const float LogWidth = 0.3f; // from this width on TreeGenBranch.getBlockId gives logs

    private const float StemFrom = 2f; // blocks a trunk of several spreads before it is a limb

    private readonly TreeGenConfig config;
    private readonly TreeGenBlocks blocks; // the config's, without resin logs: those need the original's own state
    private readonly ForestFloorSystem forestFloor;
    private readonly int[] branchIds;

    /// <summary>The game's generator this one stands in for.</summary>
    public ITreeGenerator Original { get; }

    private static readonly MethodInfo clone = AccessTools.Method(typeof(object), "MemberwiseClone");

    /// <summary>Null if it isn't the game's generator, or a tree without limbs (cypress) or a shrub.</summary>
    /// <param name="branchIds">The slim branch blocks of the tree's wood (<see cref="BlockTreeBranch.Ids"/>).</param>
    public static SlimTreeGenerator TryCreate(ITreeGenerator original, TreeGenConfig cfg, int[] branchIds)
    {
        if (original is not TreeGen || branchIds == null || !HasLimbs(cfg)) return null;
        return new SlimTreeGenerator(original, cfg, branchIds);
    }

    /// <summary>Whether a tree has limbs to replace: not a shrub, and not only a trunk.</summary>
    public static bool HasLimbs(TreeGenConfig cfg) =>
        cfg?.treeBlocks != null && cfg.trunks?.Length > 0 && cfg.branches?.Length > 0 && cfg.sizeMultiplier >= 0.5f && cfg.treeBlocks.logBlockId > 0;

    private SlimTreeGenerator(ITreeGenerator original, TreeGenConfig cfg, int[] branchIds)
    {
        Original = original;
        config = cfg;
        this.branchIds = branchIds;
        blocks = (TreeGenBlocks)clone.Invoke(cfg.treeBlocks, null);
        blocks.otherLogBlockCode = null;
        forestFloor = OwnTreeGenerator.ForestFloorOf(original);
    }

    /// <summary>The game's generator behind a slim one, or the generator itself.</summary>
    public static ITreeGenerator Unwrap(ITreeGenerator gen) => gen is SlimTreeGenerator s ? s.Original : gen;

    /// <summary>One limb, or the top of a trunk where it gets thinner than a log.</summary>
    private sealed class Limb
    {
        /// <summary>Where it leaves its parent, then every step. Relative to the tree's base.</summary>
        public readonly List<Vec3d> Path = new();
        /// <summary>For each step after the first point: whether the game would place a log or branchy leaves there.</summary>
        public readonly List<bool> Wood = new();
        /// <summary>One of several trunks that has spread away from the foot (acacia): a heavy limb.</summary>
        public bool Stem;
    }

    /// <summary>One tree while it grows. Worldgen runs on several threads, so nothing of it is kept in the generator.</summary>
    private sealed class Growing
    {
        public IBlockAccessor Ba;
        public BlockPos Pos, At;
        public IRandom Rand;
        public int SubType, LeavesId;
        public readonly Dictionary<(int x, int y, int z), int> Placed = new(); // what the game would have placed so far
        public readonly Dictionary<(int x, int y, int z), int> Trunk = new();
        public readonly List<(int x, int y, int z)> Leaves = new();
        public readonly List<Limb> Limbs = new();
    }

    public void GrowTree(IBlockAccessor ba, BlockPos pos, TreeGenParams treeGenParams, IRandom rand)
    {
        var g = new Growing { Ba = ba, Pos = pos, At = new BlockPos(pos.dimension), Rand = rand, SubType = rand.NextInt(8) };
        g.LeavesId = blocks.GetLeaves(0, g.SubType);
        float size = treeGenParams.size * config.sizeMultiplier + config.sizeVar.nextFloat(1f, rand);
        pos.Up(config.yOffset);
        var first = config.trunks[0];
        float dieAt = Math.Max(0f, first.dieAt.nextFloat(1f, rand)), loss = first.WidthLoss(rand);
        foreach (var trunk in config.trunks)
        {
            if (rand.NextDouble() > trunk.probability) continue;
            Grow(g, trunk, 0, trunk.dx, 0f, trunk.dz, trunk.angleVert.nextFloat(1f, rand), trunk.angleHori.nextFloat(1f, rand),
                size * trunk.widthMultiplier, dieAt, loss, config.trunks.Length > 1);
        }
        Place(g, treeGenParams);
    }

    // TreeGen.growBranch, step for step.
    private void Grow(Growing g, TreeGenBranch branch, int depth, float dx, float dy, float dz, float vert, float hori, float width, float dieAt, float trunkLoss, bool wideTrunk)
    {
        if (depth > 30) return;
        var rand = g.Rand;
        float loss = depth == 0 ? trunkLoss : branch.WidthLoss(rand);
        float spacing = branch.branchSpacing.nextFloat(1f, rand), start = branch.branchStart.nextFloat(1f, rand);
        float quantity = branch.branchQuantity.nextFloat(1f, rand), multiplier = branch.branchWidthMultiplier.nextFloat(1f, rand);
        float lastBranch = 0f, length = width / loss, perStep = 1f / (width / loss);
        var limb = new Limb();
        limb.Path.Add(new Vec3d(dx, dy, dz));
        g.Limbs.Add(limb);
        float footX = dx, footZ = dz;

        for (int step = 1; width > 0f && step <= 5000; step++)
        {
            width -= loss;
            if (branch.widthlossCurve + width / 20f < 1f) loss *= branch.widthlossCurve + width / 20f;
            float sequence = perStep * (step - 1);
            if (width < dieAt) break;
            float v = branch.angleVertEvolve.nextFloat(vert, sequence), h = branch.angleHoriEvolve.nextFloat(hori, sequence);
            float sinV = GameMath.FastSin(v), cosH = GameMath.FastCos(h), sinH = GameMath.FastSin(h);
            float trunkOffsetX = Math.Max(-0.5f, Math.Min(0.5f, 0.7f * sinV * cosH)), trunkOffsetZ = Math.Max(-0.5f, Math.Min(0.5f, 0.7f * sinV * sinH));
            float drag = branch.gravityDrag * (float)Math.Sqrt(dx * dx + dz * dz);
            dx += sinV * cosH / Math.Max(1f, Math.Abs(drag));
            dy += Math.Min(1f, Math.Max(-1f, GameMath.FastCos(v) - drag));
            dz += sinV * sinH / Math.Max(1f, Math.Abs(drag));

            int id = branch.getBlockId(rand, width, blocks, (TreeGen)Original, g.SubType);
            if (id == 0) break;
            var cell = ((int)Math.Floor(dx), (int)Math.Floor(dy), (int)Math.Floor(dz));
            var state = Resume(g, cell, id, wideTrunk);
            if (state == PlaceResumeState.Stop) return;
            bool log = width >= LogWidth && !branch.NoLogs, wood = log || id != g.LeavesId;
            if (depth == 0 && wideTrunk && log && (dx - footX) * (dx - footX) + (dz - footZ) * (dz - footZ) > StemFrom * StemFrom) limb.Stem = true;
            if (depth == 0 && log && !limb.Stem)
            {
                if (state == PlaceResumeState.CanPlace) { g.Placed[cell] = id; g.Trunk[cell] = id; }
                limb.Path.Clear(); // the limb starts at the last log
                limb.Path.Add(new Vec3d(dx, dy, dz));
            }
            else
            {
                if (state == PlaceResumeState.CanPlace) { g.Placed[cell] = id; if (!wood) g.Leaves.Add(cell); }
                limb.Path.Add(new Vec3d(dx, dy, dz));
                limb.Wood.Add(wood);
            }

            float far = (float)Math.Sqrt(dx * dx + dy * dy + dz * dz) / length;
            if (far < start || !(far > lastBranch + spacing * (1f - far))) continue;
            spacing = branch.branchSpacing.nextFloat(1f, rand);
            lastBranch = far;
            float count = branch.branchQuantityEvolve != EvolvingNatFloat.NoValueSet ? branch.branchQuantityEvolve.nextFloat(quantity, sequence) : branch.branchQuantity.nextFloat(1f, rand);
            if (rand.NextDouble() < count % 1.0) count++;
            width = Fork(g, (int)count, branch, depth + 1, width, multiplier, sequence, h, dx + trunkOffsetX, dy, dz + trunkOffsetZ, trunkLoss);
        }
    }

    // TreeGen.GrowBranchesHere, step for step.
    private float Fork(Growing g, int count, TreeGenBranch branch, int depth, float width, float multiplier, float sequence, float hori, float dx, float dy, float dz, float trunkLoss)
    {
        var rand = g.Rand;
        float last = 0f, minApart = Math.Min((float)Math.PI / 5f, branch.branchHorizontalAngle.var / 5f);
        bool first = true;
        var child = config.branches[Math.Min(depth, config.branches.Length) - 1];
        while (count-- > 0)
        {
            width *= branch.branchWidthLossMul;
            float angle = hori + branch.branchHorizontalAngle.nextFloat(1f, rand);
            for (int tries = 10; !first && Math.Abs(angle - last) < minApart && tries > 0; tries--)
            {
                float other = hori + branch.branchHorizontalAngle.nextFloat(1f, rand);
                if (Math.Abs(angle - last) < Math.Abs(other - last)) angle = other;
            }
            float childWidth = branch.branchWidthMultiplierEvolve != EvolvingNatFloat.NoValueSet
                ? width * branch.branchWidthMultiplierEvolve.nextFloat(multiplier, sequence)
                : branch.branchWidthMultiplier.nextFloat(width, rand);
            Grow(g, child, depth, dx, dy, dz, branch.branchVerticalAngle.nextFloat(1f, rand), angle, childWidth, Math.Max(0f, branch.dieAt.nextFloat(1f, rand)), trunkLoss, false);
            first = false;
            last = hori + angle;
        }
        return width;
    }

    private enum PlaceResumeState { CannotPlace, CanPlace, Stop }

    // TreeGen.getPlaceResumeState, with the tree's own blocks looked up in what it would have placed so far.
    private PlaceResumeState Resume(Growing g, (int x, int y, int z) cell, int wantedId, bool wideTrunk)
    {
        var p = g.At.Set(g.Pos.X + cell.x, g.Pos.Y + cell.y, g.Pos.Z + cell.z);
        if (p.X < 0 || p.Y < 0 || p.Z < 0 || p.X >= g.Ba.MapSizeX || p.Y >= g.Ba.MapSizeY || p.Z >= g.Ba.MapSizeZ) return PlaceResumeState.Stop;
        if (!g.Placed.TryGetValue(cell, out int id)) id = g.Ba.GetBlockId(p);
        if (id == -1) return PlaceResumeState.CannotPlace;
        if (id == 0) return PlaceResumeState.CanPlace;
        Block there = g.Ba.GetBlock(id), wanted = g.Ba.GetBlock(wantedId);
        if ((there.Fertility == 0 || wanted.BlockMaterial != EnumBlockMaterial.Wood) && there.BlockMaterial != EnumBlockMaterial.Leaves
            && there.Replaceable < 6000 && !wideTrunk && !config.treeBlocks.blockIds.Contains(id)) return PlaceResumeState.Stop;
        return wanted.Replaceable <= there.Replaceable ? PlaceResumeState.CanPlace : PlaceResumeState.CannotPlace;
    }

    /// <summary>Builds the limbs and places the tree: trunk, leaves, then branches from the trunk outwards.</summary>
    private void Place(Growing g, TreeGenParams p)
    {
        var limbs = new SlimLimbs(1f);
        limbs.AddTrunk(g.Trunk.Keys);
        foreach (var limb in g.Limbs) AddLimb(g, limbs, limb);

        short[] outline = OwnTreeGenerator.StartForestFloor(p.skipForestFloor ? null : forestFloor);
        double resin = blocks.otherLogBlockId > 0 ? p.otherBlockChance * blocks.otherLogChance : 0;
        foreach (var (cell, id) in g.Trunk)
        {
            var at = g.At.Set(g.Pos.X + cell.x, g.Pos.Y + cell.y, g.Pos.Z + cell.z);
            bool other = id == blocks.logBlockId && resin > 0 && g.Rand.NextDouble() < resin;
            g.Ba.SetBlock(other ? blocks.otherLogBlockId : id, at);
            Moss(g, at, p);
            Vines(g, at, p);
            if (outline != null) OwnTreeGenerator.MarkOutline(outline, cell.x, cell.z);
        }
        limbs.Place((cell, kind) =>
        {
            if (cell.x == 0 && cell.y == 0 && cell.z == 0) return false; // the ground the tree stands on
            var at = g.At.Set(g.Pos.X + cell.x, g.Pos.Y + cell.y, g.Pos.Z + cell.z);
            if (at.Y <= 0 || at.Y >= g.Ba.MapSizeY || !OwnTreeGenerator.CanPlaceBranch(g.Ba, at)) return false;
            g.Ba.SetBlock(branchIds[kind], at);
            if (outline != null) OwnTreeGenerator.MarkOutline(outline, cell.x, cell.z);
            return true;
        });
        foreach (var cell in g.Leaves)
        {
            if (limbs.Has(cell)) continue;
            var at = g.At.Set(g.Pos.X + cell.x, g.Pos.Y + cell.y, g.Pos.Z + cell.z);
            if (at.Y <= 0 || at.Y >= g.Ba.MapSizeY) continue;
            g.Ba.SetBlock(g.LeavesId, at);
            Vines(g, at, p);
            if (outline != null) OwnTreeGenerator.MarkOutline(outline, cell.x, cell.z);
        }
        OwnTreeGenerator.FinishForestFloor(outline == null ? null : forestFloor, g.Ba, config, g.Pos, g.Rand, p.treesInChunkGenerated);
    }

    /// <summary>
    /// A limb's wood reaches as far as the game's logs and branchy leaves did, less the last bit, and at least halfway
    /// out: many conifers have limbs that are nearly all leaves. A twig of a block or so is only leaves.
    /// </summary>
    private static void AddLimb(Growing g, SlimLimbs limbs, Limb limb)
    {
        int steps = limb.Wood.Count, wood = limb.Wood.LastIndexOf(true) + 1, slim = wood;
        if (wood < steps)
        {
            double length = 0;
            for (int i = 1; i <= steps; i++) length += limb.Path[i].DistanceTo(limb.Path[i - 1]);
            slim = length < 2.2 ? 0 : (int)Math.Ceiling(Math.Max(wood * 0.8, steps * 0.5));
        }
        for (int i = slim + 1; i <= wood; i++)
        {
            var q = limb.Path[i];
            var cell = ((int)Math.Floor(q.X), (int)Math.Floor(q.Y), (int)Math.Floor(q.Z));
            if (!g.Trunk.ContainsKey(cell)) g.Leaves.Add(cell);
        }
        if (slim == 0) return;
        if (limb.Stem) limbs.Add(limb.Path.GetRange(0, slim + 1), 12, 8);
        else limbs.Add(limb.Path.GetRange(0, slim + 1));
    }

    // Moss and vines as in TreeGen.PlaceBlocks.
    private void Moss(Growing g, BlockPos at, TreeGenParams p)
    {
        if (!(p.mossGrowthChance > 0f) || config.treeBlocks.mossDecorBlock == null) return;
        double roll = g.Rand.NextDouble();
        int side = p.hemisphere != EnumHemisphere.North ? 2 : 0;
        for (int i = 2; i >= 0 && !(roll > p.mossGrowthChance * i); i--)
        {
            var face = BlockFacing.HORIZONTALS[side % 4];
            if (!g.Ba.GetBlock(at.AddCopy(face)).SideSolid[face.Opposite.Index]) g.Ba.SetDecor(config.treeBlocks.mossDecorBlock, at, face);
            side += g.Rand.NextInt(4);
        }
    }

    private void Vines(Growing g, BlockPos at, TreeGenParams p)
    {
        if (!(p.vinesGrowthChance > 0f) || !(g.Rand.NextDouble() < p.vinesGrowthChance) || config.treeBlocks.vinesBlock == null) return;
        var face = BlockFacing.HORIZONTALS[g.Rand.NextInt(4)];
        var q = at.AddCopy(face);
        float left = 1f + g.Rand.NextInt(11) * (p.vinesGrowthChance + 0.2f);
        while (g.Ba.GetBlockId(q) == 0 && left-- > 0f)
        {
            var block = left <= 0f && config.treeBlocks.vinesEndBlock != null ? config.treeBlocks.vinesEndBlock : config.treeBlocks.vinesBlock;
            block.TryPlaceBlockForWorldGen(g.Ba, q, face, g.Rand);
            q.Down();
        }
    }
}
