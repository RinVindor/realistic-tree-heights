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
/// Grows a weeping willow in the real species' form, in place of the game's willow generator. The game's
/// TreeGen grows straight limbs that turn at a fixed rate, so it can't make limbs that rise and arch over,
/// or a rounded crown. This one builds the tree from its parts directly:
/// - a short trunk (20-28% of the height), 2x2 from 15 m;
/// - 3 to 6 limbs, each a curve from the top of the trunk up under a domed crown, logs for their thick
///   first part, plus a leader into the middle of the dome, and each limb carrying on outwards just under
///   the crown's surface;
/// - the crown: leaves spread through the top 1.6 m of a dome (half an ellipsoid), with twigs back to the
///   nearest limb;
/// - hanging curtains from the outer 70% of the crown, longer towards the edge, where they reach close to
///   the ground, so the trunk stays visible under the crown.
/// Sizes follow the game's size roll: the typical willow is about 14 m tall with a crown 14 to 17 m wide.
/// Blocks come from the willow's own treegen file: logs, leaves, and the branchy leaves the game uses
/// on top of a willow crown.
/// </summary>
public class WillowGenerator : ITreeGenerator
{
    private const int Log = 1, Leaf = 2;

    /// <summary>Height in blocks of a tree at the median worldgen size.</summary>
    public const float TypicalHeight = 14f;
    private const float TypicalSize = 0.758f;

    private readonly TreeGenConfig config;
    private readonly ForestFloorSystem forestFloor;
    private readonly float heightScale;
    private readonly int logId, leavesId, topLeavesId;

    private static readonly FieldInfo forestFloorField = AccessTools.Field(typeof(TreeGen), "forestFloor");
    private static readonly MethodInfo clearOutline = AccessTools.Method(typeof(ForestFloorSystem), "ClearOutline");
    private static readonly MethodInfo getOutline = AccessTools.Method(typeof(ForestFloorSystem), "GetOutline");
    private static readonly MethodInfo createForestFloor = AccessTools.Method(typeof(ForestFloorSystem), "CreateForestFloor");

    /// <summary>Null if the game's willow can't be read (another mod's generator, or a renamed field).</summary>
    public static WillowGenerator TryCreate(ITreeGenerator original, TreeGenConfig cfg, float heightScale)
    {
        if (original is not TreeGen || cfg?.treeBlocks == null) return null;
        var b = cfg.treeBlocks;
        // 1.22.x has no topLeavesBlockId, and no willow either; use branchy leaves where it is missing.
        int top = typeof(TreeGenBlocks).GetField("topLeavesBlockId")?.GetValue(b) is int t && t > 0 ? t : b.leavesBranchyBlockId;
        if (b.logBlockId <= 0 || b.leavesBlockId <= 0 || top <= 0) return null;
        var ffs = forestFloorField?.GetValue(original) as ForestFloorSystem;
        return new WillowGenerator(cfg, ffs, heightScale, b.logBlockId, b.leavesBlockId, top);
    }

    public WillowGenerator(TreeGenConfig config, ForestFloorSystem forestFloor, float heightScale, int logId, int leavesId, int topLeavesId)
    {
        this.config = config;
        this.forestFloor = forestFloor;
        this.heightScale = heightScale;
        this.logId = logId;
        this.leavesId = leavesId;
        this.topLeavesId = topLeavesId;
    }

    public void GrowTree(IBlockAccessor ba, BlockPos pos, TreeGenParams treeGenParams, IRandom rand)
    {
        float size = treeGenParams.size * config.sizeMultiplier + config.sizeVar.nextFloat(1f, rand);
        var blocks = Shape(size, rand);

        bool floor = forestFloor != null && !treeGenParams.skipForestFloor && clearOutline != null && getOutline != null && createForestFloor != null;
        short[] outline = null;
        if (floor)
        {
            clearOutline.Invoke(forestFloor, null);
            outline = getOutline.Invoke(forestFloor, null) as short[];
        }

        // The highest leaf of each column gets the branchy "top" leaves, as the game's willow does.
        var top = new Dictionary<(int, int), int>();
        foreach (var kv in blocks)
        {
            if (kv.Value != Leaf) continue;
            var col = (kv.Key.x, kv.Key.z);
            if (!top.TryGetValue(col, out int y) || kv.Key.y > y) top[col] = kv.Key.y;
        }

        var p = new BlockPos(pos.dimension);
        foreach (var kv in blocks)
        {
            var (x, y, z) = kv.Key;
            p.Set(pos.X + x, pos.Y + 1 + y, pos.Z + z);
            if (p.Y <= 0 || p.Y >= ba.MapSizeY) continue;
            int id = kv.Value == Log ? logId : top[(x, z)] == y ? topLeavesId : leavesId;
            if (!CanPlace(ba, p, kv.Value == Log)) continue;
            ba.SetBlock(id, p);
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

    /// <summary>Block offsets from the base (y 0 = first block above the ground) and Log or Leaf.</summary>
    internal Dictionary<(int x, int y, int z), int> Shape(float size, IRandom rand)
    {
        float U(float a, float b) => a + (b - a) * rand.NextFloat();
        var blocks = new Dictionary<(int x, int y, int z), int>();
        void Put(double x, double y, double z, int b)
        {
            var k = ((int)Math.Floor(x), (int)Math.Floor(y), (int)Math.Floor(z));
            if (k.Item2 < 0) return;
            if (b == Log || !blocks.ContainsKey(k)) blocks[k] = b;
        }
        void Line(Vec3d a, Vec3d b, int bid)
        {
            double d = a.DistanceTo(b);
            int k = Math.Max(1, (int)(d / 0.4));
            for (int j = 0; j <= k; j++)
            {
                double t = (double)j / k;
                Put(a.X + (b.X - a.X) * t, a.Y + (b.Y - a.Y) * t, a.Z + (b.Z - a.Z) * t, bid);
            }
        }

        float H = GameMath.Clamp(TypicalHeight * size / TypicalSize * heightScale, 5f, 30f);
        int Ht = Math.Max(2, (int)Math.Round(H * U(0.2f, 0.28f)));
        float R = H * U(0.5f, 0.6f);
        bool wide = H >= 15;

        // Trunk, leaning a little.
        float lx = U(-0.06f, 0.06f), lz = U(-0.06f, 0.06f);
        for (int y = 0; y <= Ht; y++)
        {
            Put(lx * y, y, lz * y, Log);
            if (wide && y < Ht) { Put(lx * y + 1, y, lz * y, Log); Put(lx * y, y, lz * y + 1, Log); Put(lx * y + 1, y, lz * y + 1, Log); }
        }
        float c = wide ? 1f : 0.5f;
        var T = new Vec3d(lx * Ht + c, Ht + 0.5, lz * Ht + c);

        // The crown: half an ellipsoid over the trunk.
        double cy = Ht + (H - Ht) * 0.42, Rv = H - cy;
        double Surface(double r) => cy + Rv * Math.Sqrt(Math.Max(0, 1 - (r / R) * (r / R)));

        // Limbs: curves from the top of the trunk to just under the crown, then along it, outwards.
        var limbPts = new List<Vec3d>();
        int n = 3 + rand.NextInt(3) + (H > 16 ? 1 : 0);
        float az0 = U(0, GameMath.TWOPI);
        float logShare = 0.3f + 0.3f * GameMath.Clamp((H - 6) / 14f, 0, 1);
        for (int i = 0; i <= n; i++)
        {
            float az, r;
            if (i < n) { az = az0 + i * GameMath.TWOPI / n + U(-0.35f, 0.35f); r = R * U(0.45f, 0.7f); }
            else { az = U(0, GameMath.TWOPI); r = R * U(0, 0.15f); } // the leader
            var A = new Vec3d(T.X + r * Math.Cos(az), Surface(r) - U(1, 2), T.Z + r * Math.Sin(az));
            var C = new Vec3d(T.X + (A.X - T.X) * 0.15, T.Y + (A.Y - T.Y) * 0.85, T.Z + (A.Z - T.Z) * 0.15);
            var prev = T;
            const int k = 40;
            for (int j = 1; j <= k; j++)
            {
                double t = (double)j / k, u = 1 - t;
                var q = new Vec3d(u * u * T.X + 2 * u * t * C.X + t * t * A.X, u * u * T.Y + 2 * u * t * C.Y + t * t * A.Y, u * u * T.Z + 2 * u * t * C.Z + t * t * A.Z);
                Line(prev, q, t < logShare ? Log : Leaf);
                prev = q;
                limbPts.Add(q);
            }
            double dx = Math.Cos(az), dz = Math.Sin(az);
            for (int j = 0; j < (int)(R * 0.35); j++)
            {
                double nx = prev.X + dx, nz = prev.Z + dz;
                var q = new Vec3d(nx, Surface(Math.Sqrt((nx - T.X) * (nx - T.X) + (nz - T.Z) * (nz - T.Z))) - 2.2, nz);
                Line(prev, q, Leaf);
                prev = q;
                limbPts.Add(q);
            }
        }

        // Leaves through the top of the dome, twigs back to the nearest limb, and the hanging curtains.
        int m = (int)(Math.PI * R * R * 1.2);
        var hang = new List<(Vec3d p, double f)>();
        for (int i = 0; i < m; i++)
        {
            double r = R * Math.Sqrt(rand.NextFloat()), a = U(0, GameMath.TWOPI);
            var p = new Vec3d(T.X + r * Math.Cos(a), Surface(r) - U(0, 1.6f), T.Z + r * Math.Sin(a));
            Put(p.X, p.Y, p.Z, Leaf);
            if (rand.NextFloat() < 0.25f)
            {
                Vec3d near = null; double best = double.MaxValue;
                foreach (var q in limbPts) { double d = q.SquareDistanceTo(p); if (d < best) { best = d; near = q; } }
                if (near != null && best < 16) Line(near, p, Leaf);
            }
            if (r > R * 0.3 && rand.NextFloat() < 0.35f) hang.Add((p, r / R));
        }
        foreach (var (p, f) in hang)
        {
            double clear = 1 + (Ht + 1) * Math.Max(0, 1 - f);
            int len = (int)((p.Y - clear) * U(0.35f, 1f));
            for (int j = 1; j <= len; j++) Put(p.X, p.Y - j, p.Z, Leaf);
        }

        return blocks;
    }
}
